/**
 * The part of the document that runs the editing commands of the browser.
 *
 * execCommand is marked as deprecated, but there is no other way to change a text field and keep its undo
 * history (or to undo and redo), and the clipboard API is missing on sites without https. All browsers support it.
 */
interface EditCommands {
	execCommand(command: string, showUI?: boolean, value?: string): boolean;
}

const editCommands: EditCommands = document;

/**
 * Runs an editing command of the browser in the text field (it gets the focus, a toolbar button has it after
 * the click).
 */
export function runEditCommand(input: HTMLTextAreaElement, command: 'undo' | 'redo' | 'cut' | 'copy' | 'delete' | 'insertText', value?: string): boolean {
	input.focus();

	return editCommands.execCommand(command, false, value);
}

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
		? start === end || runEditCommand(input, 'delete')
		: runEditCommand(input, 'insertText', text);

	if (!done) {
		input.setRangeText(text, start, end, 'end');
		input.dispatchEvent(new Event('input', { bubbles: true }));
	}
}
