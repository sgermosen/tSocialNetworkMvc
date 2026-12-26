(function () {
    'use strict';

    const { toast } = window.Tetas;
    const connection = new signalR.HubConnectionBuilder()
        .withUrl('/hub')
        .withAutomaticReconnect({ nextRetryDelayInMilliseconds: retry => Math.min(1000 * 2 ** retry.previousRetryCount, 30000) })
        .configureLogging(signalR.LogLevel.None)
        .build();
    const ready = [];

    const kinds = {
        post: 'megaphone',
        comment: 'message-square',
        reaction: 'smile-plus',
        assignment: 'clipboard-list',
        assignmentDue: 'clock',
        grade: 'award',
        joinRequest: 'user-plus',
        joinApproved: 'user-check',
        quiz: 'trophy',
        quizLive: 'radio',
        report: 'flag'
    };

    function paint(name, value) {
        document.querySelectorAll(`[data-counter="${name}"]`).forEach(badge => {
            badge.textContent = value > 99 ? '99+' : value;
            badge.hidden = !value;
        });
    }

    async function refresh() {
        if (!document.querySelector('[data-counter]')) {
            return;
        }
        try {
            const response = await window.Tetas.send('/contadores');
            const counters = await response.json();
            paint('messages', counters.messages);
            paint('notifications', counters.notifications);
        } catch (error) {
            return;
        }
    }

    async function inbox() {
        const current = document.querySelector('[data-inbox]');
        if (!current) {
            return;
        }
        try {
            const response = await window.Tetas.send(`/mensajes/lista?actual=${current.dataset.inbox || ''}`);
            current.replaceWith(window.Tetas.fragment(await response.text()));
        } catch (error) {
            return;
        }
    }

    connection.on('notify', data => {
        refresh();
        if (!data.quiet && location.pathname !== data.url && !document.body.classList.contains('live')) {
            toast(data.message, { url: data.url, icon: kinds[data.kind] || 'bell' });
        }
    });

    connection.on('message', data => {
        const open = document.querySelector('[data-chat]');
        if (open && Number(open.dataset.chat) === data.conversationId && !document.hidden) {
            return;
        }
        refresh();
        inbox();
        if (!data.isMine && !data.quiet && !document.body.classList.contains('live')) {
            toast(`${data.senderName}: ${data.body || 'te envió un archivo'}`, { url: `/mensajes/${data.conversationId}`, icon: 'message-circle' });
        }
    });

    connection.on('read', refresh);

    connection.on('class', data => {
        const url = `/clases/${data.id}`;
        if (!data.isMember && (location.pathname === url || location.pathname.startsWith(`${url}/`))) {
            location.reload();
        }
    });

    connection.onreconnected(() => {
        refresh();
        ready.forEach(action => action());
    });

    async function start() {
        try {
            await connection.start();
            ready.forEach(action => action());
        } catch (error) {
            setTimeout(start, 5000);
        }
    }

    window.Tetas.live = {
        connection,
        refresh,
        inbox,
        whenReady(action) {
            ready.push(action);
            if (connection.state === signalR.HubConnectionState.Connected) {
                action();
            }
        }
    };

    document.addEventListener('visibilitychange', () => {
        if (!document.hidden) {
            refresh();
        }
    });

    start();
}());
