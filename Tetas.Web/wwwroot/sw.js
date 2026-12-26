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
