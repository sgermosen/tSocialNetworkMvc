(function () {
    'use strict';

    const { toast, send } = window.Tetas;
    const { user, pushKey } = document.body.dataset;
    const cards = document.querySelectorAll('[data-push]');
    const supported = 'serviceWorker' in navigator && 'PushManager' in window && 'Notification' in window;
    const apple = /iPhone|iPad/.test(navigator.userAgent) || (navigator.platform === 'MacIntel' && navigator.maxTouchPoints > 1);
    const chosen = 'avisos';
    const refused = 'avisos-luego';

    function encode(buffer) {
        return btoa(String.fromCharCode(...new Uint8Array(buffer))).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
    }

    async function current() {
        const worker = await navigator.serviceWorker.ready;
        return worker.pushManager.getSubscription();
    }

    async function subscribe() {
        const worker = await navigator.serviceWorker.ready;
        try {
            return await worker.pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: pushKey });
        } catch (error) {
            throw new Error('Este navegador no pudo activar los avisos. Prueba con otro o inténtalo más tarde.');
        }
    }

    async function save(subscription) {
        const { endpoint, keys } = subscription.toJSON();
        const body = new FormData();
        body.set('Endpoint', endpoint);
        body.set('PublicKey', keys.p256dh);
        body.set('Secret', keys.auth);
        await send('/avisos/navegador', { method: 'POST', body });
    }

    async function state() {
        if (!supported) {
            return apple && !navigator.standalone ? 'install' : 'missing';
        }
        if (Notification.permission === 'denied') {
            return 'blocked';
        }
        const active = Notification.permission === 'granted' && localStorage.getItem(chosen) === user && await current();
        return active ? 'on' : 'off';
    }

    async function paint() {
        const now = await state();
        cards.forEach(card => {
            const offered = card.dataset.offer === 'true';
            const hidden = offered && (localStorage.getItem(refused) === user || (now !== 'off' && now !== 'install'));
            card.hidden = now === 'missing' || hidden;
            card.querySelectorAll('[data-push-state]').forEach(item => {
                item.hidden = item.dataset.pushState !== now;
            });
        });
    }

    async function turnOn() {
        if (await Notification.requestPermission() !== 'granted') {
            return;
        }
        await save(await subscribe());
        localStorage.setItem(chosen, user);
        sessionStorage.setItem(chosen, user);

        const worker = await navigator.serviceWorker.ready;
        await worker.showNotification('Avisos activados', {
            body: 'Así te enterarás de lo nuevo en tus clases.',
            tag: '/avisos',
            icon: '/img/icon-192.png',
            badge: '/img/icon-aviso.png',
            lang: 'es',
            data: '/avisos'
        });
    }

    async function turnOff() {
        const subscription = await current();
        localStorage.removeItem(chosen);
        if (subscription) {
            const body = new FormData();
            body.set('endpoint', subscription.endpoint);
            await send('/avisos/navegador/quitar', { method: 'POST', body });
            await subscription.unsubscribe();
        }
    }

    async function keep() {
        if (Notification.permission !== 'granted' || localStorage.getItem(chosen) !== user || sessionStorage.getItem(chosen) === user) {
            return;
        }
        let subscription = await current();
        if (subscription && encode(subscription.options.applicationServerKey) !== pushKey) {
            await subscription.unsubscribe();
            subscription = null;
        }
        await save(subscription || await subscribe());
        sessionStorage.setItem(chosen, user);
    }

    async function forget() {
        sessionStorage.removeItem(chosen);
        const worker = await navigator.serviceWorker.getRegistration();
        const subscription = worker && await worker.pushManager.getSubscription();
        if (subscription) {
            await subscription.unsubscribe();
        }
    }

    const actions = {
        on: turnOn,
        off: turnOff,
        later: () => localStorage.setItem(refused, user)
    };

    cards.forEach(card => card.addEventListener('click', async event => {
        const button = event.target.closest('[data-push-do]');
        if (!button || button.hasAttribute('aria-busy')) {
            return;
        }
        button.setAttribute('aria-busy', 'true');
        try {
            await actions[button.dataset.pushDo]();
        } catch (error) {
            toast(error.message, { bad: true });
        }
        button.removeAttribute('aria-busy');
        await paint();
    }));

    if (!user) {
        if (supported) {
            forget().catch(() => null);
        }
        return;
    }

    if (location.pathname === '/cuenta/clave') {
        sessionStorage.removeItem(chosen);
        return;
    }

    if (supported) {
        keep().catch(() => null).then(paint);
    } else {
        paint();
    }
}());
