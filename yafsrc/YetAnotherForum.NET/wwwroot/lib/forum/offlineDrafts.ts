/**
 * The texts written offline (kept in the local storage of the browser by the address that saves their draft):
 * offline.ts saves them as drafts when the user is online again. No code runs when the module is loaded.
 */

/** The local storage of the texts written offline. */
export const offlineDraftsKey = 'yaf-offline-drafts';

/** A text written offline. */
export interface OfflineDraft {
	userId: string;
	time: string;
	values: { subject: string; description: string; message: string };
}

/** Reads the texts written offline. */
export function readOfflineDrafts(): Record<string, OfflineDraft> {
	try {
		return JSON.parse(localStorage.getItem(offlineDraftsKey) ?? '{}') as Record<string, OfflineDraft>;
	} catch {
		return {};
	}
}

/** Keeps a text written offline (by the address that saves its draft). */
export function keepOfflineDraft(saveUrl: string, values: OfflineDraft['values']): void {
	const userId = document.getElementById('OfflineReading')?.dataset.userId;

	if (!userId) {
		return;
	}

	const drafts = readOfflineDrafts();

	drafts[saveUrl] = { userId: userId, time: new Date().toISOString(), values: values };

	localStorage.setItem(offlineDraftsKey, JSON.stringify(drafts));
}

/** Forgets a text written offline (it was saved as a draft). */
export function forgetOfflineDraft(saveUrl: string): void {
	const drafts = readOfflineDrafts();

	if (drafts[saveUrl]) {
		delete drafts[saveUrl];
		localStorage.setItem(offlineDraftsKey, JSON.stringify(drafts));
	}
}
