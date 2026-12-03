import { editText } from '../editor/textEdit';

const _global = (window /* browser */ || global /* node */) as any;

/**
 * The canned replies of the moderators (the dropdown above the editor): a click inserts the text at the cursor of
 * the WYSIWYG editor (SCEditor) or of the BB code editor.
 */
document.addEventListener('click', event => {
	const item = (event.target as HTMLElement).closest<HTMLElement>('[data-canned-reply]');

	if (!item) {
		return;
	}

	event.preventDefault();

	const field = document.getElementById(item.dataset.cannedTarget ?? '') as HTMLTextAreaElement | null;
	const text = item.dataset.cannedReply ?? '';

	if (!field) {
		return;
	}

	const editor = _global.sceditor?.instance(field);

	if (editor) {
		// the text is BB code: SCEditor converts it in the WYSIWYG mode
		editor.insert(text, null, true, true, true);
		editor.focus();
		return;
	}

	editText(field, field.selectionStart, field.selectionEnd, text);
});
