/// <reference lib="WebWorker" />

// export empty type because of tsc --isolatedModules flag
export type { };
declare const self: ServiceWorkerGlobalScope;

// Service Worker for PWA

// Update 'version' if you need to refresh the cache
var CACHE_NAME = '{version}';
var offlineUrl = '{offlineRoute}';

// The topics saved for reading offline (see lib/forum/offline.ts): kept when the service worker is updated
const offlineCache = 'yaf-offline-topics';
const offlineIndexUrl = '/offline/index.json';

// Offline page when the pre-cached offline page is missing, styled like the YAF theme
// (keep in sync with WebEssentials.PWA/ServiceWorker/Files/offline.html)
const offlineHtml = `<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<meta name="color-scheme" content="light dark">
<title>Offline</title>
<style>
:root{--yaf-body-bg:#f7fafc;--yaf-body-color:#2d3748;--yaf-secondary-color:#4a5568;--yaf-heading-color:#1f1c3c;--yaf-card-bg:#fff;--yaf-card-border:rgba(58,96,170,.15);--yaf-primary:#3a60aa;--yaf-primary-hover:#4e4596;--yaf-icon-color:#3a60aa;--yaf-icon-bg:rgba(58,96,170,.1)}
@media (prefers-color-scheme:dark){:root{--yaf-body-bg:#1e2335;--yaf-body-color:#e2e8f0;--yaf-secondary-color:#a0aec0;--yaf-heading-color:#f7fafc;--yaf-card-bg:#323954;--yaf-card-border:rgba(255,255,255,.12);--yaf-icon-color:#93a8cf;--yaf-icon-bg:rgba(147,168,207,.15)}}
*,*::before,*::after{box-sizing:border-box}
body{margin:0;min-height:100vh;display:flex;align-items:center;justify-content:center;padding:1.5rem;font:1rem/1.5 system-ui,-apple-system,"Segoe UI",Roboto,"Helvetica Neue","Noto Sans","Liberation Sans",Arial,sans-serif;color:var(--yaf-body-color);background-color:var(--yaf-body-bg)}
main{width:100%;max-width:28rem;padding:2.5rem 2rem 2rem;text-align:center;background-color:var(--yaf-card-bg);border:1px solid var(--yaf-card-border);border-top:.25rem solid var(--yaf-primary);border-radius:.75rem;box-shadow:0 .5rem 1.5rem rgba(31,28,60,.08)}
.icon{display:inline-flex;align-items:center;justify-content:center;width:4.5rem;height:4.5rem;margin-bottom:1.25rem;border-radius:50%;color:var(--yaf-icon-color);background-color:var(--yaf-icon-bg)}
h1{margin:0 0 .5rem;font-size:1.5rem;font-weight:600;line-height:1.2;color:var(--yaf-heading-color)}
p{margin:0 0 1.5rem;color:var(--yaf-secondary-color)}
button{display:inline-block;padding:.375rem 1rem;font:inherit;color:#fff;background-color:var(--yaf-primary);border:1px solid var(--yaf-primary);border-radius:.5rem;cursor:pointer;transition:background-color .15s ease-in-out,border-color .15s ease-in-out}
button:hover{background-color:var(--yaf-primary-hover);border-color:var(--yaf-primary-hover)}
button:focus-visible{outline:0;box-shadow:0 0 0 .25rem rgba(58,96,170,.4)}
</style>
</head>
<body>
<main>
<div class="icon" aria-hidden="true"><svg xmlns="http://www.w3.org/2000/svg" width="36" height="36" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M12 20h.01"/><path d="M8.5 16.43a5 5 0 0 1 7 0"/><path d="M5 12.86a10 10 0 0 1 5.17-2.69"/><path d="M19 12.86a10 10 0 0 0-2-1.39"/><path d="M2 8.82a15 15 0 0 1 4.18-2.65"/><path d="M22 8.82a15 15 0 0 0-11.29-3.76"/><path d="m2 2 20 20"/></svg></div>
<h1>Oops! - You're offline</h1>
<p>Please check your internet connection.</p>
<button type="button" onclick="location.reload()">Try again</button>
</main>
</body>
</html>`;

// Install event
self.addEventListener('install', (event) => {
    event.waitUntil(
        caches.open(CACHE_NAME).then((cache) => {
            // @ts-ignore
            return cache.addAll([offlineUrl, {routes}]);
        })
    );
    self.skipWaiting();
});

// Activate event
self.addEventListener('activate', (event) => {
    event.waitUntil(
        caches.keys().then((cacheNames) => {
            return Promise.all(
                cacheNames.map((cacheName) => {
                    if (cacheName !== CACHE_NAME && cacheName !== offlineCache) {
                        return caches.delete(cacheName);
                    }
                })
            );
        })
    );
    self.clients.claim();
});

// Fetch event - Network first, then fallback to cache
self.addEventListener('fetch', (event) => {
    const { request } = event;

    // Skip non-GET requests
    if (request.method !== 'GET') {
        return;
    }

    // Skip non-http(s) requests (e.g. chrome-extension:, blob:)
    if (!/^https?:$/i.test(new URL(request.url).protocol)) {
        return;
    }

    // Page navigations are never cached (see offlineFallback) - only static assets are.
    const isNavigation = request.mode === 'navigate';

    event.respondWith(
	    fetch(request)
	    .then((response) => {
		    // Cache successful, same-origin, uncompressed asset responses only.
		    // Navigation (HTML) responses are intentionally excluded: caching a Response
		    // whose Content-Encoding header (e.g. gzip) no longer matches its already-decoded
		    // body causes Safari on iOS to fail rendering the cached copy and offer it as a
		    // file download instead of the page when it's later served from the fetch() catch handler.
		    if (
			    !isNavigation &&
			    response &&
			    response.ok &&
			    response.type === 'basic' &&
			    !response.headers.has('Content-Encoding')
		    ) {
			    const responseClone = response.clone();
			    caches.open(CACHE_NAME).then((cache) => {
				    cache.put(request, responseClone);
			    });
		    }
		    return response;
	    })
	    .catch(() => offlineFallback(request, isNavigation))
    );
});

async function offlineFallback(request: Request, isNavigation: boolean): Promise<Response> {
    // For page navigations, always fall back to the pre-cached offline page rather than a
    // stale cached copy of the request itself.
    if (isNavigation) {
        // a topic saved for reading offline, or the list of the saved topics
        const saved = await savedTopicPage(request) ?? await savedTopicsPage();

        if (saved) {
	        return saved;
        }

        const offlinePage = await caches.match(offlineUrl);

        if (offlinePage) {
	        return offlinePage;
        }

        return new Response(offlineHtml,
	        {
		        status: 503,
		        statusText: 'Service Unavailable',
		        headers: new Headers({
			        'Content-Type': 'text/html; charset=utf-8'
		        })
	        });
    }

    // For assets, serve the cached copy if we have one.
    const cached = await caches.match(request);

    if (cached) {
	    return cached;
    }

    return new Response('Oops! - You\'re offline - Please check your internet connection.',
        {
	        status: 503,
	        statusText: 'Service Unavailable',
	        headers: new Headers({
		        'Content-Type': 'text/plain'
	        })
        });
}

/** The saved topics and the texts of the offline pages (written by lib/forum/offline.ts). */
interface OfflineIndex {
	lang: string;
	dir: string;
	texts: Record<string, string>;
	topics: { id: number; name: string; forum: string; url: string; savedAt: string }[];
}

async function readOfflineIndex(): Promise<OfflineIndex | null> {
	const cache = await caches.open(offlineCache);
	const response = await cache.match(offlineIndexUrl);

	if (!response) {
		return null;
	}

	try {
		return await response.json() as OfflineIndex;
	} catch {
		return null;
	}
}

function escapeHtml(text: string): string {
	return (text ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]!));
}

function formatTime(iso: string, lang: string): string {
	try {
		return new Date(iso).toLocaleString(lang || undefined, { dateStyle: 'medium', timeStyle: 'short' });
	} catch {
		return iso;
	}
}

/** The saved copy of a topic (its address or the one of its print view), with a notice when it was saved. */
async function savedTopicPage(request: Request): Promise<Response | null> {
	const match = /\/(?:topic|PrintTopic)\/(\d+)(?:[\/?#]|$)/i.exec(new URL(request.url).pathname);

	if (!match) {
		return null;
	}

	const cache = await caches.open(offlineCache);
	const copy = await cache.match(`/offline/topic/${match[1]}`);

	if (!copy) {
		return null;
	}

	const index = await readOfflineIndex();
	const topic = index?.topics.find(t => t.id === Number(match[1]));

	let html = await copy.text();

	const notice = index && topic
		? `<div class="alert alert-warning rounded-0 mb-0 text-center offline-copy" role="status">${escapeHtml(index.texts.copy.replace('{0}', formatTime(topic.savedAt, index.lang)))}</div>`
		: '';

	const body = html.search(/<body[^>]*>/i);

	if (body >= 0 && notice) {
		const end = html.indexOf('>', body) + 1;
		html = html.slice(0, end) + notice + html.slice(end);
	}

	return new Response(html, { headers: { 'Content-Type': 'text/html; charset=utf-8' } });
}

/** The list of the saved topics when the page that was opened is not saved. */
async function savedTopicsPage(): Promise<Response | null> {
	const index = await readOfflineIndex();

	if (!index || index.topics.length === 0) {
		return null;
	}

	const style = /<style>[\s\S]*?<\/style>/.exec(offlineHtml)?.[0] ?? '';

	const items = index.topics
		.slice()
		.sort((a, b) => a.name.localeCompare(b.name))
		.map(t => `<li><a href="${escapeHtml(t.url)}">${escapeHtml(t.name)}</a><span>${escapeHtml(t.forum)} · ${escapeHtml(formatTime(t.savedAt, index.lang))}</span></li>`)
		.join('');

	const html = `<!DOCTYPE html>
<html lang="${escapeHtml(index.lang)}" dir="${escapeHtml(index.dir || 'ltr')}">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<meta name="color-scheme" content="light dark">
<title>${escapeHtml(index.texts.title)}</title>
${style}
<style>
main{max-width:40rem;text-align:start}
ul{list-style:none;margin:0 0 1.5rem;padding:0}
li{padding:.6rem 0;border-top:1px solid var(--yaf-card-border)}
li a{display:block;font-weight:600;color:var(--yaf-primary);text-decoration:none}
li a:hover{text-decoration:underline}
li span{font-size:.875rem;color:var(--yaf-secondary-color)}
</style>
</head>
<body>
<main>
<h1>${escapeHtml(index.texts.title)}</h1>
<p>${escapeHtml(index.texts.info)}</p>
<ul>${items}</ul>
<button type="button" onclick="location.reload()">${escapeHtml(index.texts.retry)}</button>
</main>
</body>
</html>`;

	return new Response(html, {
		status: 503,
		statusText: 'Service Unavailable',
		headers: { 'Content-Type': 'text/html; charset=utf-8' }
	});
}

// Handle push notifications
self.addEventListener('push', (event) => {

    if (!event.data) {
	    return;
    }

    const data: CustomNotificationOptions = event.data.json();

    const unreadCount = data.unreadCount;

    // Set or clear the badge.
    if (navigator.setAppBadge) {
	    if (unreadCount && unreadCount > 0) {
		    navigator.setAppBadge(unreadCount);
	    } else {
		    navigator.clearAppBadge();
	    }
    }

    // Parse push event data if available
	const notification: CustomNotificationOptions = {
		title: data.title,
		body: data.body,
		icon: data.icon,
        badge: data.badge,
		image: data.image,
		// @ts-ignore
		vibrate: [200, 100, 200],
		tag: `push-notification-${Date.now()}`,
        requireInteraction: true,
        silent: false,
        actions: [
	        {
		        action: data.data.url, title: data.data.action
	        },
	        {
                action: 'close', title: data.data.close
	        }
        ]
	};

    event.waitUntil(
        self.registration.showNotification(data.title!, notification)
    );
});

// Handle notification clicks
self.addEventListener('notificationclick', (event) => {
    const action = event.action;

    event.notification.close();

    event.waitUntil(
		// @ts-ignore
        clients.matchAll({ type: 'window', includeUncontrolled: true }).then((clientList) => {
            // Check if app window already exists
            for (let i = 0; i < clientList.length; i++) {
                const client = clientList[i];
                if (client.url === '/' && 'focus' in client) {
                    return client.focus();
                }
            }
            // If not, open new window
            // @ts-ignore
            if (clients.openWindow) {
                if (action && action !== 'close') {
	                // @ts-ignore
	                return clients.openWindow(action);
                };
            }
        })
    );
});

// Handle notification close
self.addEventListener('notificationclose', (event) => {
});

interface CustomNotificationOptions {
	unreadCount?: number;
    actions?: NotificationAction[];
    title?: string;
	badge?: string;
	body?: string;
	data?: any;
	dir?: NotificationDirection;
	icon?: string;
	image?: string;
	lang?: string;
	renotify?: boolean;
	requireInteraction?: boolean;
	silent?: boolean;
	tag?: string;
	timestamp?: number;
	vibrate?: VibratePattern;
}

interface NotificationAction {
	action: string;
	icon?: string;
	title: string;
}