(function () {
    'use strict';

    const year = 60 * 60 * 24 * 365;
    const icons = '/icons.svg';

    function setCookie(name, value) {
        document.cookie = `${name}=${encodeURIComponent(value)}; path=/; max-age=${year}; samesite=lax`;
    }

    function h(tag, props, ...children) {
        const element = document.createElement(tag);
        Object.entries(props || {}).forEach(([key, value]) => {
            if (value === null || value === undefined || value === false) {
                return;
            }
            if (key.startsWith('on')) {
                element.addEventListener(key.slice(2), value);
            } else {
                element.setAttribute(key, value === true ? '' : value);
            }
        });
        children.flat().forEach(child => {
            if (child !== null && child !== undefined && child !== false) {
                element.append(child);
            }
        });
        return element;
    }

    function icon(name) {
        const space = 'http://www.w3.org/2000/svg';
        const svg = document.createElementNS(space, 'svg');
        svg.setAttribute('class', 'icon');
        svg.setAttribute('aria-hidden', 'true');
        const use = document.createElementNS(space, 'use');
        use.setAttribute('href', `${icons}#${name}`);
        svg.append(use);
        return svg;
    }

    function fragment(html) {
        const template = document.createElement('template');
        template.innerHTML = html;
        return template.content;
    }

    function toast(text, options) {
        const settings = options || {};
        const box = document.getElementById('toasts');
        const item = h(settings.url ? 'a' : 'div', { class: settings.bad ? 'toast bad' : 'toast', href: settings.url },
            icon(settings.icon || (settings.bad ? 'circle-alert' : 'circle-check')), text);
        box.append(item);
        while (box.children.length > 3) {
            box.firstElementChild.remove();
        }
        setTimeout(() => item.remove(), settings.bad ? 8000 : 5500);
    }

    function token() {
        const input = document.querySelector('input[name="__RequestVerificationToken"]');
        return input ? input.value : '';
    }

    async function send(url, options) {
        const settings = options || {};
        const headers = { 'X-Requested-With': 'fetch' };
        if (settings.method && settings.method !== 'GET') {
            headers['X-CSRF-TOKEN'] = token();
        }

        let response;
        try {
            response = await fetch(url, { method: settings.method || 'GET', body: settings.body, headers, credentials: 'same-origin' });
        } catch (error) {
            throw new Error('No hay conexión. Revisa tu internet e inténtalo otra vez.');
        }

        if (response.redirected && new URL(response.url).pathname === '/entrar') {
            location.href = `/entrar?returnUrl=${encodeURIComponent(location.pathname)}`;
            throw new Error('Tu sesión terminó. Entra otra vez.');
        }

        if (!response.ok) {
            const type = response.headers.get('content-type') || '';
            const text = type.startsWith('text/plain') ? await response.text() : '';
            const messages = {
                401: 'Tu sesión terminó. Entra otra vez.',
                403: 'No tienes permiso para hacer eso.',
                404: 'Eso ya no existe.',
                413: 'El archivo es demasiado grande.',
                429: 'Vas muy rápido. Espera un minuto.'
            };
            throw new Error(text || messages[response.status] || 'Algo falló. Inténtalo otra vez.');
        }

        return response;
    }

    function find(origin, selector) {
        if (!selector) {
            return null;
        }
        if (selector.startsWith('closest:')) {
            const parts = selector.slice(8).split(' ');
            const parent = origin.closest(parts[0]);
            return parent && parts.length > 1 ? parent.querySelector(parts.slice(1).join(' ')) : parent;
        }
        return document.querySelector(selector);
    }

    function closeMenu(menu) {
        const focused = menu.contains(document.activeElement);
        menu.removeAttribute('open');
        if (focused) {
            menu.querySelector('summary').focus();
        }
    }

    function closeMenus() {
        document.querySelectorAll('details.menu[open]').forEach(closeMenu);
    }

    function stops(root) {
        return Array.from(root ? root.querySelectorAll('a[href], button, summary') : [])
            .filter(x => x.getClientRects().length && !x.closest('details:not([open]) > :not(summary)'));
    }

    function keepFocus(target, change) {
        if (!target.contains(document.activeElement)) {
            change();
            return;
        }
        target.querySelectorAll('details.menu[open]').forEach(closeMenu);
        const before = stops(target);
        const place = before.indexOf(document.activeElement);
        const marker = document.createComment('');
        target.before(marker);
        change();
        const after = stops(target.isConnected ? target : marker.nextElementSibling || marker.previousElementSibling);
        const same = place === before.length - 1 ? after.length - 1 : Math.min(Math.max(place, 0), after.length - 1);
        marker.remove();
        (after[same] || document.getElementById('contenido'))?.focus({ preventScroll: true });
    }

    function swap(target, mode, html) {
        if (!target) {
            return;
        }
        if (mode === 'remove') {
            keepFocus(target, () => target.remove());
            return;
        }

        const content = fragment(html);
        const nodes = Array.from(content.children);
        if (mode === 'append') {
            target.append(content);
        } else if (mode === 'replace') {
            keepFocus(target, () => target.replaceWith(content));
        } else if (mode === 'after-composer') {
            target.querySelectorAll('[data-empty]').forEach(e => e.remove());
            target.querySelector('.composer').after(content);
        } else {
            keepFocus(target, () => target.replaceChildren(content));
        }
        nodes.forEach(prepare);
    }

    function busy(form, on) {
        form.querySelectorAll('button').forEach(button => {
            if (on) {
                button.setAttribute('aria-busy', 'true');
            } else {
                button.removeAttribute('aria-busy');
            }
        });
    }

    async function submitRemote(form, submitter) {
        const body = new FormData(form);
        if (submitter && submitter.name) {
            body.set(submitter.name, submitter.value);
        }

        const target = find(form, form.dataset.target);
        busy(form, true);
        try {
            const response = await send(form.getAttribute('action'), { method: 'POST', body });
            const type = response.headers.get('content-type') || '';
            if (type.includes('json')) {
                const data = await response.json();
                if (data.redirect) {
                    clearDraft(form);
                    leaving = true;
                    location.assign(data.redirect);
                    return;
                }
                if (data.toast) {
                    toast(data.toast);
                }
                closeDialog();
            } else {
                swap(target, form.dataset.swap, await response.text());
            }

            if (form.hasAttribute('data-reset')) {
                form.reset();
                form.classList.remove('open');
                form.querySelectorAll('[data-files]').forEach(clearFiles);
                form.querySelectorAll('[data-autosize]').forEach(fit);
                if (form.classList.contains('composer')) {
                    document.activeElement.blur();
                    stops(form.nextElementSibling)[0]?.focus({ preventScroll: true });
                }
            }
            form.querySelectorAll('details.menu[open]').forEach(closeMenu);
            busy(form, false);
        } catch (error) {
            busy(form, false);
            toast(error.message, { bad: true });
        }
    }

    const dialog = document.getElementById('dialog');

    function closeDialog() {
        if (dialog && dialog.open) {
            dialog.close();
        }
    }

    function openDialog(content) {
        closeMenus();
        dialog.replaceChildren(content);
        prepare(dialog);
        dialog.showModal();
    }

    function confirmAction(form) {
        return new Promise(resolve => {
            const danger = /eliminar|suspender|bloquear|quitar|sacar|salir|borrar/i.test(form.dataset.yes || '');
            const accept = h('button', { class: danger ? 'button danger' : 'button', type: 'button', onclick: () => finish(true) },
                form.dataset.yes || 'Continuar');
            const cancel = h('button', { class: 'button plain', type: 'button', onclick: () => finish(false) }, 'Cancelar');

            function finish(answer) {
                dialog.removeEventListener('close', onClose);
                closeDialog();
                resolve(answer);
            }

            function onClose() {
                finish(false);
            }

            openDialog(h('div', { class: 'inner' },
                h('h2', null, form.dataset.confirm),
                form.dataset.detail ? h('p', { class: 'soft' }, form.dataset.detail) : null,
                h('div', { class: 'foot' }, cancel, accept)));
            dialog.addEventListener('close', onClose);
            cancel.focus();
        });
    }

    function fieldError(field) {
        const data = field.dataset;
        const value = field.value.trim();
        const group = field.type === 'radio'
            ? field.form.querySelector(`input[name="${CSS.escape(field.name)}"]:checked`)
            : null;

        if (data.valRequired && field.type !== 'checkbox' && !(field.type === 'radio' ? group : value)) {
            return data.valRequired;
        }
        if (field.type === 'checkbox') {
            return data.valRange && !field.checked ? data.valRange : null;
        }
        if (!value || field.type === 'radio') {
            return null;
        }
        if (data.valEmail && !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value)) {
            return data.valEmail;
        }
        if (data.valLength && ((data.valLengthMin && field.value.length < Number(data.valLengthMin))
            || (data.valLengthMax && field.value.length > Number(data.valLengthMax)))) {
            return data.valLength;
        }
        if (data.valRange && field.type === 'number'
            && (Number(value) < Number(data.valRangeMin) || Number(value) > Number(data.valRangeMax))) {
            return data.valRange;
        }
        if (data.valEqualto) {
            const other = field.form.querySelector(`[name$="${CSS.escape(data.valEqualtoOther.replace('*.', ''))}"]`);
            return other && other.value !== field.value ? data.valEqualto : null;
        }
        return null;
    }

    function showError(field, message) {
        const box = field.form.querySelector(`[data-valmsg-for="${CSS.escape(field.name)}"]`);
        field.setAttribute('aria-invalid', message ? 'true' : 'false');
        field.classList.toggle('input-validation-error', Boolean(message));
        if (box) {
            box.textContent = message || '';
            box.className = message ? 'field-validation-error' : 'field-validation-valid';
        }
    }

    function validate(form) {
        const wrong = Array.from(form.querySelectorAll('[data-val="true"]')).filter(field => {
            if (field.disabled || field.type === 'hidden') {
                return false;
            }
            const message = fieldError(field);
            showError(field, message);
            return message;
        });
        if (wrong.length) {
            wrong[0].focus();
        }
        return wrong.length === 0;
    }

    let leaving = false;

    document.addEventListener('submit', async event => {
        const form = event.target;
        if (form.dataset.sent === 'true') {
            event.preventDefault();
            return;
        }

        if (!validate(form)) {
            event.preventDefault();
            return;
        }

        const needsAnswer = form.dataset.confirm && form.dataset.answer !== 'yes';
        const remote = form.hasAttribute('data-remote');
        if (!needsAnswer && !remote) {
            if (!event.defaultPrevented && (form.getAttribute('method') || '').toLowerCase() === 'post' && form.method !== 'dialog') {
                form.dataset.sent = 'true';
                setTimeout(() => { delete form.dataset.sent; }, 6000);
            }
            return;
        }

        event.preventDefault();
        const submitter = event.submitter;
        if (needsAnswer && !await confirmAction(form)) {
            return;
        }
        if (remote) {
            await submitRemote(form, submitter);
            return;
        }
        form.dataset.answer = 'yes';
        form.requestSubmit(submitter || undefined);
    });

    function fit(area) {
        area.style.height = 'auto';
        area.style.height = `${area.scrollHeight + 2}px`;
    }

    const picked = new WeakMap();

    function fileSize(bytes) {
        return bytes < 1024 * 1024 ? `${Math.max(1, Math.round(bytes / 1024))} KB` : `${(bytes / 1024 / 1024).toFixed(1)} MB`;
    }

    function paintFiles(picker) {
        const list = picker.querySelector('.picked');
        const input = picker.querySelector('input[type="file"]');
        const files = picked.get(picker) || [];
        const data = new DataTransfer();
        files.forEach(file => data.items.add(file));
        input.files = data.files;

        list.querySelectorAll('[data-new]').forEach(row => {
            const image = row.querySelector('img');
            if (image) {
                URL.revokeObjectURL(image.src);
            }
            row.remove();
        });
        files.forEach((file, index) => {
            const preview = file.type.startsWith('image/')
                ? h('img', { src: URL.createObjectURL(file), alt: '' })
                : icon('file-text');
            list.append(h('div', { class: 'file', 'data-new': true }, preview,
                h('span', { class: 'grow' }, h('b', null, file.name), h('small', null, fileSize(file.size))),
                h('button', {
                    class: 'round', type: 'button', onclick: () => {
                        files.splice(index, 1);
                        paintFiles(picker);
                    }
                }, icon('x'), h('span', { class: 'sr' }, `Quitar ${file.name}`))));
        });
        const composer = picker.closest('.composer');
        if (composer && files.length) {
            composer.classList.add('open');
        }
    }

    function clearFiles(picker) {
        picked.set(picker, []);
        paintFiles(picker);
    }

    function addFiles(picker, files) {
        const input = picker.querySelector('input[type="file"]');
        const limit = Number(picker.dataset.max || 20) * 1024 * 1024;
        const allowed = (input.accept || '').split(',').map(x => x.trim().toLowerCase()).filter(Boolean);
        const list = picked.get(picker) || [];
        Array.from(files).forEach(file => {
            const extension = `.${file.name.split('.').pop().toLowerCase()}`;
            if (file.size > limit) {
                toast(`«${file.name}» pesa más de ${picker.dataset.max || 20} MB.`, { bad: true });
            } else if (allowed.length && !allowed.includes(extension) && !allowed.includes(file.type)) {
                toast(`No se puede adjuntar «${file.name}». Prueba con PDF, imágenes o documentos.`, { bad: true });
            } else if (list.length >= 10) {
                toast('Puedes adjuntar hasta 10 archivos.', { bad: true });
            } else {
                list.push(file);
            }
        });
        picked.set(picker, list);
        paintFiles(picker);
    }

    function draftKey(area) {
        return `borrador:${document.body.dataset.user || ''}:${area.dataset.draft}`;
    }

    function clearDraft(form) {
        form.querySelectorAll('[data-draft]').forEach(area => localStorage.removeItem(draftKey(area)));
    }

    function prepare(root) {
        const all = selector => (root.matches && root.matches(selector) ? [root] : []).concat(Array.from(root.querySelectorAll(selector)));

        all('[data-autosize]').forEach(fit);
        all('.dividers [aria-current]').forEach(tab => {
            tab.parentElement.scrollLeft = tab.offsetLeft - (tab.parentElement.clientWidth - tab.offsetWidth) / 2;
        });
        all('[data-draft]').forEach(area => {
            const saved = localStorage.getItem(draftKey(area));
            if (saved && saved !== area.value) {
                area.value = saved;
                fit(area);
            }
        });
        all('[data-zone]').forEach(input => { input.value = Intl.DateTimeFormat().resolvedOptions().timeZone; });
        all('[data-val="true"]').forEach(field => {
            if (field.form) {
                field.form.noValidate = true;
            }
        });
    }

    document.addEventListener('input', event => {
        const target = event.target;
        if (target.matches('[data-autosize]')) {
            fit(target);
        }
        if (target.getAttribute('aria-invalid') === 'true') {
            showError(target, fieldError(target));
        }
        if (target.matches('[data-draft]')) {
            localStorage.setItem(draftKey(target), target.value);
        }
        if (target.closest('.composer')) {
            target.closest('.composer').classList.add('open');
        }
        if (target.matches('[data-filter]')) {
            const text = target.value.trim().normalize('NFD').replace(/\p{M}/gu, '').toLowerCase();
            document.querySelectorAll(`${target.dataset.filter} > li`).forEach(item => {
                item.hidden = !item.textContent.normalize('NFD').replace(/\p{M}/gu, '').toLowerCase().includes(text);
            });
        }
    });

    document.addEventListener('change', event => {
        const target = event.target;
        if (target.matches('[data-files] input[type="file"]')) {
            const files = Array.from(target.files);
            addFiles(target.closest('[data-files]'), files);
        }
        if (target.matches('[type="radio"][data-val="true"], [type="checkbox"][data-val="true"]')) {
            showError(target, fieldError(target));
        }
        if (target.matches('[data-autosubmit]') && target.value) {
            target.form.requestSubmit();
        }
        if (target.closest('[data-theme-choices]')) {
            setCookie('tema', target.value);
            if (target.value === 'auto') {
                document.documentElement.removeAttribute('data-theme');
            } else {
                document.documentElement.dataset.theme = target.value;
            }
        }
        if (target.closest('[data-reasons]')) {
            const reason = target.form.querySelector('[name="Reason"]');
            const known = Array.from(target.form.querySelectorAll('[data-reasons] input')).map(x => x.value);
            if (!reason.value || known.includes(reason.value)) {
                reason.value = target.value;
            }
        }
    });

    document.addEventListener('keydown', event => {
        const target = event.target;
        const desktop = matchMedia('(hover: hover) and (pointer: fine)').matches;
        if (event.key === 'Enter' && !event.shiftKey && !event.isComposing && desktop && target.matches('[data-enter]')) {
            event.preventDefault();
            if (target.value.trim() || target.form.querySelector('[data-new]')) {
                target.form.requestSubmit();
            }
        }
        if (event.key === 'Escape') {
            closeMenus();
        }
    });

    async function load(link, onLoad) {
        link.setAttribute('aria-busy', 'true');
        try {
            const response = await send(link.dataset.load || link.getAttribute('href'));
            onLoad(await response.text());
        } catch (error) {
            toast(error.message, { bad: true });
        }
        link.removeAttribute('aria-busy');
    }

    document.addEventListener('click', event => {
        const target = event.target;

        document.querySelectorAll('details.menu[open]').forEach(menu => {
            if (!menu.contains(target)) {
                menu.removeAttribute('open');
            }
        });

        if (target === dialog) {
            closeDialog();
        }

        const modified = event.ctrlKey || event.metaKey || event.shiftKey;
        const opener = target.closest('a[data-dialog]');
        if (opener && !modified) {
            event.preventDefault();
            closeMenus();
            load(opener, html => openDialog(fragment(html)));
            return;
        }

        const more = target.closest('[data-more]');
        if (more && !modified) {
            event.preventDefault();
            load(more, html => swap(more.closest('.more'), 'replace', html));
            return;
        }

        const comments = target.closest('[data-load]');
        if (comments && !modified) {
            event.preventDefault();
            load(comments, html => {
                swap(comments.closest('.post').querySelector('.comments'), 'inner', html);
                comments.remove();
            });
            return;
        }

        const button = target.closest('button');
        if (!button) {
            return;
        }

        if (button.hasAttribute('data-close')) {
            if (dialog && dialog.open) {
                closeDialog();
            } else {
                history.back();
            }
        }
        if (button.dataset.copy) {
            navigator.clipboard.writeText(button.dataset.copy)
                .then(() => toast('Copiado.'))
                .catch(() => toast(`No se pudo copiar. El texto es: ${button.dataset.copy}`, { bad: true }));
        }
        if (button.hasAttribute('data-print')) {
            window.print();
        }
        if (button.dataset.fullscreen) {
            document.querySelector(button.dataset.fullscreen).requestFullscreen?.();
        }
        if (button.hasAttribute('data-reveal')) {
            const input = button.parentElement.querySelector('input');
            const show = input.type === 'password';
            input.type = show ? 'text' : 'password';
            button.replaceChildren(icon(show ? 'eye-off' : 'eye'), h('span', { class: 'sr' }, show ? 'Ocultar contraseña' : 'Mostrar contraseña'));
        }
        if (button.hasAttribute('data-unpick')) {
            button.closest('.file').remove();
        }
        if (button.hasAttribute('data-edit') || button.hasAttribute('data-edit-cancel')) {
            const comment = button.closest('.comment');
            const editing = button.hasAttribute('data-edit');
            comment.querySelector('[data-text]').hidden = editing;
            comment.querySelector('[data-editor]').hidden = !editing;
            button.closest('details.menu')?.removeAttribute('open');
            if (editing) {
                const area = comment.querySelector('[data-editor] textarea');
                fit(area);
                area.focus();
            }
        }
    });

    document.addEventListener('toggle', event => {
        const menu = event.target;
        if (!menu.matches || !menu.matches('details.menu[open]')) {
            return;
        }
        const box = menu.querySelector('.pop');
        menu.classList.remove('up');
        box.style.translate = 'none';
        const pop = box.getBoundingClientRect();
        const edge = document.documentElement.clientWidth - 8;
        box.style.translate = `${pop.right > edge ? edge - pop.right : Math.max(0, 8 - pop.left)}px`;
        const floor = innerHeight - (matchMedia('(min-width: 1000px)').matches ? 8 : 84);
        menu.classList.toggle('up', pop.bottom > floor && menu.getBoundingClientRect().top > pop.height + 70);
    }, true);

    ['dragover', 'drop', 'paste'].forEach(name => document.addEventListener(name, event => {
        const form = event.target.closest && event.target.closest('form');
        const picker = form && form.querySelector('[data-files]');
        const files = (event.dataTransfer || event.clipboardData || {}).files;
        if (!picker) {
            return;
        }
        if (name === 'dragover') {
            event.preventDefault();
        } else if (files && files.length) {
            event.preventDefault();
            addFiles(picker, files);
        }
    }));

    setCookie('tz', Intl.DateTimeFormat().resolvedOptions().timeZone);
    document.querySelectorAll('#toasts .toast').forEach(item => setTimeout(() => item.remove(), 6000));

    window.Tetas = { h, icon, fragment, toast, send, swap, clearFiles, fit, addFiles, confirmAction, isLeaving: () => leaving };
    prepare(document);

    if ('serviceWorker' in navigator && window.isSecureContext) {
        navigator.serviceWorker.register('/sw.js').catch(() => null);
    }
}());
