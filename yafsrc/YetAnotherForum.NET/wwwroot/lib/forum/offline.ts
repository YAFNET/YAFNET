/**
 * Reading offline: the print views of the watched topics of the user (and of the topics saved with "Save for
 * reading offline") are kept in the cache of the browser, the service worker serves them when there is no
 * connection. A text written offline is kept in the browser and saved as a draft when the user is online again.
 */

import { forgetOfflineDraft, readOfflineDrafts } from './offlineDrafts';

const _global = (window /* browser */ || global /* node */) as any;

/** The cache of the saved topics (the service worker keeps it when it is updated). */
export const offlineCache = 'yaf-offline-topics';

/** The list of the saved topics and the texts of the offline pages, in the cache (read by the service worker). */
export const offlineIndexUrl = '/offline/index.json';

/** The local storage of the time of the last update of the saved topics. */
const syncKey = 'yaf-offline-sync';

/** The time between two updates of the saved topics. */
const syncInterval = 10 * 60 * 1000;

/** A topic from the server (the watched topics of the user). */
interface OfflineTopic {
	id: number;
	name: string;
	forum: string;
	lastPosted: string;
	url: string;
	printUrl: string;
}

/** A saved topic. */
interface SavedTopic extends OfflineTopic {
	savedAt: string;
	manual: boolean;
}

/** The saved topics and the texts of the offline pages. */
interface OfflineIndex {
	userId: string;
	lang: string;
	dir: string;
	texts: Record<string, string>;
	topics: SavedTopic[];
}

/** The settings of the page (only for a signed in user). */
function settings(): HTMLElement | null {
	return document.getElementById('OfflineReading');
}

/** The address of the saved copy of a topic in the cache. */
export function topicCacheUrl(id: number | string): string {
	return `/offline/topic/${id}`;
}

function canSave(): boolean {
	return 'caches' in window && 'serviceWorker' in navigator && !!navigator.serviceWorker.controller;
}

function notify(message: string, type: string): void {
	const Notify = _global.Notify;

	if (Notify && message) {
		const _ = new Notify({ message: message, icon: type === 'success' ? 'fa fa-check' : 'fa fa-info' },
			{ type: type, element: 'body', placement: { from: 'top', align: 'center' }, delay: 5000 });
	}
}

async function readIndex(cache: Cache, userId: string): Promise<OfflineIndex> {
	const response = await cache.match(offlineIndexUrl);

	let index: OfflineIndex | null = null;

	if (response) {
		try {
			index = await response.json() as OfflineIndex;
		} catch {
			index = null;
		}
	}

	// the topics of another user are not kept
	if (!index || index.userId !== userId) {
		index = { userId: userId, lang: '', dir: '', texts: {}, topics: [] };
	}

	return index;
}

async function writeIndex(cache: Cache, index: OfflineIndex, page: HTMLElement): Promise<void> {
	const data = page.dataset;

	index.lang = document.documentElement.lang;
	index.dir = document.documentElement.dir;
	index.texts = {
		title: data.title ?? '',
		info: data.info ?? '',
		copy: data.copy ?? '',
		retry: data.retry ?? ''
	};

	await cache.put(offlineIndexUrl, new Response(JSON.stringify(index), {
		headers: { 'Content-Type': 'application/json; charset=utf-8' }
	}));
}

/** Saves the print view of a topic (a new response without the headers of the compressed original). */
async function saveTopic(cache: Cache, topic: OfflineTopic): Promise<boolean> {
	try {
		const response = await fetch(topic.printUrl, { credentials: 'same-origin' });

		if (!response.ok || !(response.headers.get('Content-Type') ?? '').includes('text/html')) {
			return false;
		}

		const html = await response.text();

		await cache.put(topicCacheUrl(topic.id), new Response(html, {
			headers: { 'Content-Type': 'text/html; charset=utf-8' }
		}));

		return true;
	} catch {
		return false;
	}
}

/**
 * Updates the saved topics: the watched topics with new posts are saved again, topics that are no longer watched
 * are removed (not the ones the user saved).
 */
export async function syncTopics(force: boolean): Promise<void> {
	const page = settings();

	if (!page || !navigator.onLine || !canSave() || !page.dataset.topicsUrl) {
		return;
	}

	const last = Number(localStorage.getItem(syncKey) ?? 0);

	if (!force && Date.now() - last < syncInterval) {
		return;
	}

	localStorage.setItem(syncKey, Date.now().toString());

	let topics: OfflineTopic[];

	try {
		const response = await fetch(page.dataset.topicsUrl, {
			credentials: 'same-origin',
			headers: { 'Accept': 'application/json' }
		});

		if (!response.ok) {
			return;
		}

		topics = await response.json() as OfflineTopic[];
	} catch {
		return;
	}

	const cache = await caches.open(offlineCache);
	const index = await readIndex(cache, page.dataset.userId ?? '');

	const kept: SavedTopic[] = [];

	for (const topic of topics) {
		const saved = index.topics.find(t => t.id === topic.id);

		if (saved && saved.lastPosted === topic.lastPosted) {
			kept.push(saved);
			continue;
		}

		if (await saveTopic(cache, topic)) {
			kept.push({ ...topic, savedAt: new Date().toISOString(), manual: saved?.manual ?? false });
		} else if (saved) {
			kept.push(saved);
		}
	}

	// the topics the user saved stay, the ones that are no longer watched are removed
	for (const saved of index.topics) {
		if (kept.some(t => t.id === saved.id)) {
			continue;
		}

		if (saved.manual) {
			kept.push(saved);
		} else {
			await cache.delete(topicCacheUrl(saved.id));
		}
	}

	index.topics = kept;

	await writeIndex(cache, index, page);
}

/** The "Save for reading offline" item of the tools of a topic. */
async function initSaveButton(): Promise<void> {
	const page = settings();
	const button = document.getElementById('OfflineSave') as HTMLButtonElement | null;

	if (!page || !button || !canSave()) {
		return;
	}

	const data = button.dataset;
	const id = Number(data.offlineId);
	const text = button.querySelector<HTMLElement>('[data-offline-text]');

	const cache = await caches.open(offlineCache);

	const update = async (): Promise<boolean> => {
		const index = await readIndex(cache, page.dataset.userId ?? '');
		const saved = index.topics.some(t => t.id === id);

		if (text) {
			text.textContent = saved ? page.dataset.remove ?? '' : page.dataset.save ?? '';
		}

		return saved;
	};

	await update();

	button.classList.remove('d-none');

	button.addEventListener('click', async () => {
		const index = await readIndex(cache, page.dataset.userId ?? '');
		const saved = index.topics.find(t => t.id === id);

		if (saved) {
			await cache.delete(topicCacheUrl(id));
			index.topics = index.topics.filter(t => t.id !== id);
			await writeIndex(cache, index, page);
			notify(page.dataset.removed ?? '', 'info');
		} else {
			const topic: OfflineTopic = {
				id: id,
				name: data.offlineName ?? '',
				forum: data.offlineForum ?? '',
				lastPosted: data.offlineLastPosted ?? '',
				url: data.offlineUrl ?? '',
				printUrl: data.offlinePrintUrl ?? ''
			};

			if (!(await saveTopic(cache, topic))) {
				return;
			}

			index.topics.push({ ...topic, savedAt: new Date().toISOString(), manual: true });
			await writeIndex(cache, index, page);
			notify(page.dataset.saved ?? '', 'success');
		}

		await update();
	});
}

/** The texts the user wrote offline are saved as drafts (only the ones of the user who is signed in). */
export async function syncDrafts(): Promise<void> {
	const page = settings();
	const token = document.querySelector<HTMLInputElement>('input[name="__RequestVerificationToken"]')?.value;

	if (!page || !navigator.onLine || !token) {
		return;
	}

	const drafts = readOfflineDrafts();
	let synced = 0;

	for (const [url, draft] of Object.entries(drafts)) {
		if (draft.userId !== page.dataset.userId) {
			continue;
		}

		try {
			const response = await fetch(url, {
				method: 'POST',
				credentials: 'same-origin',
				body: JSON.stringify(draft.values),
				headers: {
					'Accept': 'application/json',
					'Content-Type': 'application/json;charset=utf-8',
					'RequestVerificationToken': token
				}
			});

			if (response.ok || response.status === 404) {
				// saved, or the topic (forum) can not be written any more
				forgetOfflineDraft(url);
				synced += response.ok ? 1 : 0;
			}
		} catch {
			// still offline
		}
	}

	if (synced > 0) {
		notify(page.dataset.synced ?? '', 'success');
	}
}

/** A signed out user: the saved topics are removed from the browser. */
async function removeTopicsOfSignedOutUser(): Promise<void> {
	if (settings() || !('caches' in window) || !document.querySelector('#yaf-main, #YafBody')) {
		return;
	}

	if (await caches.has(offlineCache)) {
		await caches.delete(offlineCache);
		localStorage.removeItem(syncKey);
	}
}

document.addEventListener('DOMContentLoaded', () => {
	removeTopicsOfSignedOutUser();

	// the service worker controls the page after it was installed
	const start = () => {
		initSaveButton();
		syncTopics(false);
	};

	if (navigator.serviceWorker?.controller) {
		start();
	} else {
		navigator.serviceWorker?.addEventListener('controllerchange', start, { once: true });
	}

	syncDrafts();

	window.addEventListener('online', () => {
		syncDrafts();
		syncTopics(true);
	});
});
