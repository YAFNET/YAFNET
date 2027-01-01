/**
 * The drafts of the post pages: the text of a new topic or a reply is saved while the user writes (a form with
 * data-draft-save-url), the server shows a saved draft again when the page is opened.
 */

import { forgetOfflineDraft, keepOfflineDraft } from './offlineDrafts';

const _global = (window /* browser */ || global /* node */) as any;

/** The time after the last change before the draft is saved. */
const saveDelay = 1500;

/** The time between two checks for changes that send no event (toolbar buttons of the editor, dialogs). */
const checkInterval = 5000;

interface DraftValues {
	subject: string;
	description: string;
	message: string;
}

/** Whether the address of a button is the one of a page handler: "?handler=Preview", or "/PostTopic/1/Preview". */
const isHandler = (address: string, handler: string): boolean =>
	new RegExp(`(?:[?&]handler=|/)${handler}(?:[?&#]|$)`, 'i').test(address);

class DraftForm {
	private readonly form: HTMLFormElement;
	private readonly saveUrl: string;
	private readonly deleteUrl: string;
	private readonly status: HTMLElement | null;
	private readonly statusText: HTMLElement | null;
	private readonly discardButton: HTMLButtonElement | null;
	private readonly messageField: HTMLTextAreaElement | null;
	private readonly subjectField: HTMLInputElement | null;
	private readonly descriptionField: HTMLInputElement | null;

	/** The values that are saved (or shown by the server when the page was opened). */
	private saved: string;
	private timer: number | undefined;
	private saving = false;
	private hasDraft: boolean;

	constructor(form: HTMLFormElement) {
		this.form = form;
		this.saveUrl = form.dataset.draftSaveUrl!;
		this.deleteUrl = form.dataset.draftDeleteUrl!;
		this.status = form.querySelector<HTMLElement>('[data-draft-status]');
		this.statusText = this.status?.querySelector<HTMLElement>('[data-draft-text]') ?? null;
		this.discardButton = this.status?.querySelector<HTMLButtonElement>('[data-draft-discard]') ?? null;
		this.messageField = form.querySelector<HTMLTextAreaElement>('textarea[name="Input.Editor"], textarea[name="QuickReplyEditor"]');
		this.subjectField = form.querySelector<HTMLInputElement>('input[name="Input.TopicSubject"]');
		this.descriptionField = form.querySelector<HTMLInputElement>('input[name="Input.TopicDescription"]');
		this.hasDraft = this.status?.dataset.draftRestored === 'true';
		this.saved = this.serialize(this.values());

		form.addEventListener('input', () => this.schedule());
		form.addEventListener('keyup', () => this.schedule());

		// posting (or canceling) the form: the text is not saved as a draft any more, the server deletes the
		// draft after it is posted; a preview keeps the draft
		form.addEventListener('submit', (event: SubmitEvent) => {
			const action = event.submitter?.getAttribute('formaction') ?? '';

			// offline the text can not be posted: it is kept and saved as a draft when the user is online again
			if (!navigator.onLine && !isHandler(action, 'Cancel')) {
				event.preventDefault();
				this.keepOffline(this.values());
				return;
			}

			if (isHandler(action, 'Preview')) {
				this.save(true);
			} else {
				this.stop();
			}
		});

		// the quick reply posts with a button (the button of the dialog is below the form)
		(form.closest('.modal') ?? form).querySelectorAll<HTMLElement>('[data-bs-save]').forEach(button => {
			button.addEventListener('click', () => {
				if (!navigator.onLine) {
					this.keepOffline(this.values());
					return;
				}

				this.stop();
			});
		});

		this.discardButton?.addEventListener('click', (event) => {
			event.preventDefault();
			this.discard();
		});

		window.setInterval(() => {
			if (this.isChanged()) {
				this.schedule();
			}
		}, checkInterval);

		// the last changes when the user leaves the page
		window.addEventListener('pagehide', () => {
			if (this.isChanged()) {
				this.save(true);
			}
		});

		// the editor (SCEditor) of the page sends its own events
		window.setTimeout(() => this.bindEditor(), 0);
	}

	private bindEditor(): void {
		const editor = this.editor();

		editor?.bind('valuechanged keyup nodechanged', () => this.schedule());
	}

	/** Gets the WYSIWYG editor of the message, or null with the BB code editor. */
	private editor(): any {
		if (!this.messageField || !_global.sceditor) {
			return null;
		}

		return _global.sceditor.instance(this.messageField) ?? null;
	}

	private values(): DraftValues {
		const editor = this.editor();

		return {
			subject: this.subjectField?.value ?? '',
			description: this.descriptionField?.value ?? '',
			message: editor ? editor.val() : this.messageField?.value ?? ''
		};
	}

	private serialize(values: DraftValues): string {
		return JSON.stringify(values);
	}

	private isEmpty(values: DraftValues): boolean {
		return !values.subject.trim() && !values.description.trim() && !values.message.trim();
	}

	private isChanged(): boolean {
		return this.serialize(this.values()) !== this.saved;
	}

	private schedule(): void {
		window.clearTimeout(this.timer);

		this.timer = window.setTimeout(() => {
			if (this.isChanged()) {
				this.save(false);
			}
		}, saveDelay);
	}

	/** The text is posted: the current values are taken as saved, nothing is saved any more. */
	private stop(): void {
		window.clearTimeout(this.timer);
		this.saved = this.serialize(this.values());
	}

	private token(): string {
		return (this.form.querySelector<HTMLInputElement>('input[name="__RequestVerificationToken"]')
			?? document.querySelector<HTMLInputElement>('input[name="__RequestVerificationToken"]'))?.value ?? '';
	}

	private save(leaving: boolean): void {
		if (this.saving && !leaving) {
			this.schedule();
			return;
		}

		const values = this.values();
		const serialized = this.serialize(values);

		// an emptied text removes the draft
		if (this.isEmpty(values)) {
			this.saved = serialized;

			if (this.hasDraft) {
				this.post(this.deleteUrl, null, leaving).then(() => {
					this.hasDraft = false;
					this.showStatus('', false);
				});
			}

			return;
		}

		this.saving = true;

		this.post(this.saveUrl, values, leaving).then(text => {
			this.saved = serialized;
			this.hasDraft = true;
			forgetOfflineDraft(this.saveUrl);
			this.showStatus(text, true);
		}).catch(error => {
			// offline (no answer): the text is kept in the browser and saved as a draft later, the next change
			// tries again
			if (!navigator.onLine || error instanceof TypeError) {
				this.keepOffline(values);
			}
		}).finally(() => {
			this.saving = false;
		});
	}

	/** Keeps the text in the browser while the user is offline (saved as a draft later, see offline.ts). */
	private keepOffline(values: DraftValues): void {
		if (this.isEmpty(values)) {
			return;
		}

		keepOfflineDraft(this.saveUrl, values);

		this.showStatus(document.getElementById('OfflineReading')?.dataset.kept ?? '', false);
	}

	private discard(): void {
		window.clearTimeout(this.timer);

		this.post(this.deleteUrl, null, false).then(text => {
			if (this.subjectField) {
				this.subjectField.value = '';
			}

			if (this.descriptionField) {
				this.descriptionField.value = '';
			}

			const editor = this.editor();

			if (editor) {
				editor.val('');
			} else if (this.messageField) {
				this.messageField.value = '';
				this.messageField.dispatchEvent(new Event('input', { bubbles: true }));
			}

			this.hasDraft = false;
			this.saved = this.serialize(this.values());
			this.showStatus(text, false);
		}).catch(() => {
			// the draft stays
		});
	}

	private post(url: string, values: DraftValues | null, keepalive: boolean): Promise<string> {
		return fetch(url, {
			method: 'POST',
			keepalive: keepalive,
			body: values ? JSON.stringify(values) : null,
			headers: {
				'Accept': 'application/json',
				'Content-Type': 'application/json;charset=utf-8',
				'RequestVerificationToken': this.token()
			}
		}).then(response => {
			if (!response.ok) {
				throw new Error(response.statusText);
			}

			return response.json();
		});
	}

	private showStatus(text: string, canDiscard: boolean): void {
		if (!this.status) {
			return;
		}

		if (this.statusText) {
			this.statusText.textContent = text;
		}

		this.discardButton?.classList.toggle('d-none', !canDiscard);
	}
}

/**
 * Starts the drafts of the forms in the scope (the page, or a dialog that was loaded later).
 */
export function initDrafts(scope: ParentNode = document): void {
	scope.querySelectorAll<HTMLFormElement>('form[data-draft-save-url]').forEach(form => {
		if (form.dataset.draftInit) {
			return;
		}

		form.dataset.draftInit = 'true';

		new DraftForm(form);
	});
}

_global.initDrafts = initDrafts;
