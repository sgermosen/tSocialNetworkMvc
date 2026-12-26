const box = 'tetas-v1';
const shell = ['/sin-conexion.html', '/css/base.css', '/css/components.css', '/css/pages.css', '/fonts/gabarito.woff2', '/fonts/atkinson.woff2'];

self.addEventListener('install', event => {
    event.waitUntil(caches.open(box).then(cache => cache.addAll(shell)).then(() => self.skipWaiting()));
});

self.addEventListener('activate', event => {
    event.waitUntil(caches.keys()
        .then(names => Promise.all(names.filter(name => name !== box).map(name => caches.delete(name))))
        .then(() => self.clients.claim()));
});

self.addEventListener('fetch', event => {
    if (event.request.mode === 'navigate') {
        event.respondWith(fetch(event.request).catch(() => caches.match('/sin-conexion.html')));
        return;
    }

    const path = new URL(event.request.url).pathname;
    if (event.request.method === 'GET' && shell.includes(path)) {
        event.respondWith(fetch(event.request).catch(() => caches.match(event.request, { ignoreSearch: true })));
    }
});

async function notify(notice) {
    const windows = await self.clients.matchAll({ type: 'window', includeUncontrolled: true });
    const mayBeSilent = /Chrome\/|Firefox\//.test(self.navigator.userAgent);
    if (mayBeSilent && windows.some(page => page.visibilityState === 'visible')) {
        return;
    }

    await self.registration.showNotification(notice.title, {
        body: notice.body,
        tag: notice.url,
        renotify: notice.renotify,
        icon: '/img/icon-192.png',
        badge: '/img/icon-aviso.png',
        lang: 'es',
        data: notice.url
    });
}

async function open(path) {
    const windows = await self.clients.matchAll({ type: 'window', includeUncontrolled: true });
    const page = windows.find(item => new URL(item.url).pathname === path);
    return page ? page.focus() : self.clients.openWindow(path);
}

self.addEventListener('push', event => {
    event.waitUntil(notify(event.data.json()));
});

self.addEventListener('notificationclick', event => {
    event.notification.close();
    event.waitUntil(open(event.notification.data));
});
