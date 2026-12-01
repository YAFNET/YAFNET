/**
 * Auto Close BBCode tags
 *
 * Original author...
 * @author itsmikita@gmail.com
 */

import { editText } from './textEdit';

export default class AutoCloseTags {
	private readonly textarea: HTMLTextAreaElement;
	private readonly autoClosingTags: string[];

	constructor(textarea: HTMLTextAreaElement) {
		this.textarea = textarea;

		this.autoClosingTags = [
			'b', 'i', 'u', 's', 'h', 'code', 'img', 'quote', 'left', 'center', 'right', 'url', 'email', 'font', 'note',
			'indent', 'list', 'color', 'size', 'albumimg', 'attach', 'youtube', 'vimeo',
			'instagram', 'twitter', 'facebook', 'googlewidget', 'spoiler', 'userlink', 'googlemaps',
			'hide', 'group-hide', 'hide-thanks', 'hide-reply-thanks', 'hide-reply', 'hide-posts',
			'dailymotion', 'audio', 'media'
		];

		this.enableAutoCloseTags();
	}

	private enableAutoCloseTags(): void {
		this.textarea.addEventListener('keydown', (event: KeyboardEvent) => {
			const keyCode = event.key;

			if (keyCode === ']') {
				const position = this.textarea.selectionStart;
				const before = this.textarea.value.substring(0, position);

				let tagName: string | undefined;

				try {
					// the names can contain a "-" (e.g. hide-thanks, group-hide)
					// @ts-ignore: Object is possibly 'null'.
					tagName = before.match(/\[([^\]]+)$/)[1].match(/^([a-z1-6-]+)/i)[1];
				} catch(e) {
					return;
				}

				// also a tag in capitals ([B] gets [/B])
				if (!tagName || !this.autoClosingTags.includes(tagName.toLowerCase())) {
					return;
				}

				// the typed ] and the closing tag in one step of the undo history, the cursor between the tags
				event.preventDefault();

				editText(this.textarea, position, this.textarea.selectionEnd, `][/${tagName}]`);

				this.textarea.setSelectionRange(position + 1, position + 1);
			}
		});
	}
}
