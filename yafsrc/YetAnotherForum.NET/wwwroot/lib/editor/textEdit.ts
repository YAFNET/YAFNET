/**
 * Replaces a part of the text of the editor (an empty part inserts the text at that position).
 *
 * The text is inserted like typed text: the change is in the undo history of the browser (a new value of the
 * text field cleared it, Undo and Ctrl+Z then mixed up the text) and the input event updates the counter.
 */
export function editText(input: HTMLTextAreaElement, start: number, end: number, text: string): void {
	input.focus();
	input.setSelectionRange(start, end);

	// an empty text deletes the part
	const done = text === ''
		? start === end || document.execCommand('delete', false)
		: document.execCommand('insertText', false, text);

	if (!done) {
		input.setRangeText(text, start, end, 'end');
		input.dispatchEvent(new Event('input', { bubbles: true }));
	}
}
