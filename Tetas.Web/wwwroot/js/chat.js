(function () {
    'use strict';

    const { send, toast, fragment, clearFiles, fit, h, live, confirmAction } = window.Tetas;
    const chat = document.querySelector('[data-chat]');
    const id = Number(chat.dataset.chat);
    const scroll = chat.querySelector('[data-scroll]');
    const form = chat.querySelector('[data-chat-form]');
    let last = Math.max(0, ...Array.from(scroll.querySelectorAll('[data-message]')).map(x => Number(x.dataset.message)));

    function atBottom() {
        return scroll.scrollHeight - scroll.scrollTop - scroll.clientHeight < 140;
    }

    function goDown() {
        scroll.scrollTop = scroll.scrollHeight;
    }

    function add(html) {
        const node = fragment(html).firstElementChild;
        if (!node || scroll.querySelector(`[data-message="${node.dataset.message}"]`)) {
            return;
        }
        const previous = Array.from(scroll.querySelectorAll('[data-message]')).pop();
        if (!previous || previous.dataset.date !== node.dataset.date) {
            scroll.append(h('p', { class: 'day', 'data-day': node.dataset.date }, 'Hoy'));
        }
        scroll.append(node);
        last = Math.max(last, Number(node.dataset.message));
    }

    async function show(messageId) {
        try {
            const down = atBottom();
            const response = await send(`/mensajes/ver/${messageId}`);
            add(await response.text());
            if (down) {
                goDown();
            }
        } catch (error) {
            toast(error.message, { bad: true });
        }
    }

    function read() {
        if (!document.hidden) {
            send(`/mensajes/${id}/leido`, { method: 'POST' }).then(live.refresh).then(live.inbox).catch(() => null);
        }
    }

    if (form) {
        form.addEventListener('submit', async event => {
            event.preventDefault();
            const area = form.querySelector('textarea');
            const picker = form.querySelector('[data-files]');
            if (!area.value.trim() && !form.querySelector('[data-new]')) {
                return;
            }

            const body = new FormData(form);
            const text = area.value;
            const button = form.querySelector('.send');
            button.setAttribute('aria-busy', 'true');
            area.value = '';
            fit(area);
            try {
                const response = await send(form.getAttribute('action'), { method: 'POST', body });
                add(await response.text());
                clearFiles(picker);
                goDown();
                live.inbox();
            } catch (error) {
                area.value = text;
                fit(area);
                toast(error.message, { bad: true });
            }
            button.removeAttribute('aria-busy');
            area.focus();
        });
    }

    chat.addEventListener('click', async event => {
        const older = event.target.closest('[data-older]');
        if (older) {
            older.setAttribute('aria-busy', 'true');
            try {
                const response = await send(older.dataset.older);
                const before = scroll.scrollHeight;
                const content = fragment(await response.text());
                const lastDay = Array.from(content.querySelectorAll('[data-day]')).pop();
                const repeated = lastDay && scroll.querySelector(`[data-day="${lastDay.dataset.day}"]`);
                if (repeated) {
                    repeated.remove();
                }
                older.closest('.more').replaceWith(content);
                scroll.scrollTop += scroll.scrollHeight - before;
            } catch (error) {
                older.removeAttribute('aria-busy');
                toast(error.message, { bad: true });
            }
            return;
        }

        const remove = event.target.closest('[data-delete-message]');
        if (remove && await confirmAction(remove)) {
            try {
                await send(`/mensajes/eliminar/${remove.dataset.deleteMessage}`, { method: 'POST' });
                erase(remove.dataset.deleteMessage);
                live.inbox();
            } catch (error) {
                toast(error.message, { bad: true });
            }
            return;
        }

        const bubble = event.target.closest('.msg');
        if (bubble && !event.target.closest('a, button')) {
            const open = bubble.classList.contains('on');
            chat.querySelectorAll('.msg.on').forEach(x => x.classList.remove('on'));
            bubble.classList.toggle('on', !open);
        }
    });

    function erase(messageId) {
        const node = scroll.querySelector(`[data-message="${messageId}"]`);
        if (node) {
            node.replaceChildren(h('i', { class: 'soft' }, 'Mensaje eliminado'));
        }
    }

    live.connection.on('message', data => {
        if (data.conversationId === id) {
            show(data.id).then(() => {
                if (!data.isMine) {
                    read();
                }
            });
        }
    });

    live.connection.on('read', data => {
        if (data.conversationId === id) {
            scroll.querySelectorAll('[data-seen="false"]').forEach(mark => {
                mark.dataset.seen = 'true';
                mark.querySelector('.sr').textContent = 'Leído';
            });
        }
    });

    live.connection.on('messageDeleted', data => {
        if (data.conversationId === id) {
            erase(data.id);
        }
    });

    live.connection.onreconnected(() => location.reload());
    document.addEventListener('visibilitychange', read);
    goDown();
    read();
}());
