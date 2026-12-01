import * as bootstrap from 'bootstrap';
import AutoCloseTags from './autoCloseTags';
import * as bootbox from '@w8tcha/bootbox';
import Mentions from './mentions';
import { editText } from './textEdit';
import IMentionOptions from './interfaces/IMentionOptions';

const _global = (window /* browser */ || global /* node */) as any;

_global.yafEditor = class yafEditor {
    Name: string;
    InsertNote: string;
    TypeTitle: string;
    UrlTitle: string;
    UrlDescription: string;
    UrlImageTitle: string;
    UrlImageDescription: string;
    Description: string;
    MediaTitle: string;

    constructor(
        name: string,
        urlTitle: string,
        urlDescription: string,
        urlImageTitle: string,
        urlImageDescription: string,
        description: string,
        mediaTitle: string,
        insertNote: string,
        typeTitle: string
    ) {
        this.Name = name;
        this.InsertNote = insertNote;
        this.TypeTitle = typeTitle;
        this.UrlTitle = urlTitle;
        this.UrlDescription = urlDescription;
        this.UrlImageTitle = urlImageTitle;
        this.UrlImageDescription = urlImageDescription;
        this.Description = description;
        this.MediaTitle = mediaTitle;

        document.querySelectorAll<HTMLTextAreaElement>('.BBCodeEditor').forEach(editor => this.InitEditor(editor));

        // the keys and the counter are handled for all editors of the page, also the ones of a dialog
        // (e.g. the quick reply dialog) that is loaded later
        document.addEventListener('keydown', handleEditorKeys);
        document.addEventListener('input', updateEditorCounter);
        document.addEventListener('change', updateEditorCounter);

        document.querySelectorAll<HTMLTextAreaElement>('.BBCodeEditor').forEach(editor => showCharactersLeft(editor));

        // the editor of a dialog (e.g. the quick reply dialog): the counter and the focus when it is shown
        document.addEventListener('shown.bs.modal', (e: Event) => {
            const editors = (e.target as HTMLElement).querySelectorAll<HTMLTextAreaElement>('.BBCodeEditor');

            editors.forEach(editor => {
                this.InitEditor(editor);
                showCharactersLeft(editor);
            });

            editors[0]?.focus();
        });
    }

    /**
     * The closing of typed tags and the mentions of an editor (once, the editor of a dialog is loaded later).
     */
    InitEditor(editor: HTMLTextAreaElement): void {
        if (editor.dataset.editorReady) {
            return;
        }

        editor.dataset.editorReady = 'true';

        new AutoCloseTags(editor);

        const mentionOptions = {} as IMentionOptions;

        // the element, not the id: the quick reply dialog uses the same id as the quick reply below the posts
        mentionOptions.element = editor;
        mentionOptions.lookup = 'user';
        mentionOptions.url = '/api/User/GetMentionUsers?users={q}';
        mentionOptions.onclick = (data: any) => { this.FormatText('userlink', data.name) };

        Mentions(mentionOptions);
    }

    /**
     * The textarea of the editor: the one of an open dialog (the quick reply dialog uses the same id as the
     * quick reply below the posts), else the one of the page.
     */
    Textarea(): HTMLTextAreaElement {
        return (document.querySelector<HTMLTextAreaElement>(`.modal.show textarea#${CSS.escape(this.Name)}`)
            ?? document.getElementById(this.Name)) as HTMLTextAreaElement;
    }

    FormatText(command: string, option: string): void {
        var textObj = this.Textarea();
        switch (command) {
            case 'undo':
                // the undo history of the text field (the button has the focus after the click)
                textObj.focus();
                document.execCommand('undo');
                break;
            case 'redo':
                textObj.focus();
                document.execCommand('redo');
                break;
            case 'bold':
                wrapSelection(textObj, '[b]', '[/b]');
                break;
            case 'italic':
                wrapSelection(textObj, '[i]', '[/i]');
                break;
            case 'underline':
                wrapSelection(textObj, '[u]', '[/u]');
                break;
            case 'strikethrough':
                wrapSelection(textObj, '[s]', '[/s]');
                break;
            case 'highlight':
                wrapSelection(textObj, '[h]', '[/h]');
                break;
            case 'code':
                wrapSelection(textObj, '[code]', '[/code]');
                break;
            case 'codelang':
                wrapSelection(textObj, `[code=${option}]`, '[/code]');
                break;
            case 'media':
                {

                    if (getCurrentSelection(textObj)) {
                        wrapSelection(textObj, '[media]', '[/media]');
                    }
                    else {
                        bootbox.prompt({
                            title: this.MediaTitle,
                            placeholder: 'https://',
                            callback: (url: string) => {
	                            // nothing is inserted when the dialog is cancelled (url is null) or no address entered
	                            if (url) {
		                            replaceSelection(textObj, `[media]${url}[/media]`);
	                            }
                            }
                        });
                    }
                }

                break;
            case 'img':
                {
                    if (getCurrentSelection(textObj)) {
                        wrapSelection(textObj, '[img]', '[/img]');
                    }
                    else {
                        bootbox.confirm({
                            title: this.UrlImageTitle,
                            message: `<form><div class="mb-3">
                                 <label for="url" class="form-label">${this.UrlImageTitle}</label> 
                                 <input type="text" class="form-control" id="url" placeholder="https://" />
                             </div>
                             <div class="mb-3">
                                 <label for="desc" class="form-label">${this.UrlImageDescription}</label>
                                 <input type="text" class="form-control" id="desc" placeholder="${this.Description}" />
                             </div></form>
                                 `,
                            callback: (result: any) => {
	                            if (result) {
		                            const url = (document.getElementById('url') as HTMLInputElement).value,
                                        desc = (document.getElementById('desc') as HTMLInputElement).value;

		                            if (desc !== '' && desc !== null) {
			                            replaceSelection(textObj, `[img=${url}]${desc}[/img]`);
		                            } else {
			                            replaceSelection(textObj, `[img]${url}[/img]`);
		                            }
	                            }

                            }
                        });
                    }
                }

                break;
            case 'quote':
                wrapSelection(textObj, '[quote]', '[/quote]');
                break;
            case 'justifyleft':
                wrapSelection(textObj, '[left]', '[/left]');
                break;
            case 'justifycenter':
                wrapSelection(textObj, '[center]', '[/center]');
                break;
            case 'justifyright':
                wrapSelection(textObj, '[right]', '[/right]');
                break;
            case 'indent':
                wrapSelection(textObj, '[indent]', '[/indent]');
                break;
            case 'outdent':
                if (getCurrentSelection(textObj)) {
                    removeFromSelection(textObj, '[indent]', '[/indent]');
                }
                break;
            case 'removeFormat':
                if (getCurrentSelection(textObj)) {
                    removeFormat(textObj);
                }
                break;
            case 'createNote':
                {
                    bootbox.confirm({
                        title: this.InsertNote,
                        message: `<form><div class="mb-3">
                                 <label for="type" class="form-label">${this.TypeTitle}</label> 
                                 <select class="form-select" id="type" aria-label="note type">
                                     <option value="primary">primary</option>
                                     <option value="secondary">secondary</option>
                                     <option value="success">success</option>
                                     <option value="danger">danger</option>
                                     <option value="warning">warning</option>
                                     <option value="info">info</option>
                                     <option value="light">light</option>
                                     <option value="dark">dark</option>
                                 </select>
                             </div>
                             <div class="mb-3">
                                 <label for="txt" class="form-label">${this.InsertNote}</label>
                                 <textarea cols="20" rows="7" id="txt" class="form-control textarea-input"></textarea>
                             </div></form>
                                 `,
                        callback: (result: any) => {
	                        if (result) {
                                const type = (document.getElementById('type') as HTMLInputElement).value,
                                    txt = (document.getElementById('txt') as HTMLInputElement).value;

		                        replaceSelection(textObj, `[note=${type}]${txt}[/note]`);
	                        }

                        }
                    });
                }

                break;
            case 'createlink':
                {
                    bootbox.confirm({
                        title: this.UrlTitle,
                        message: `<form><div class="mb-3">
                                 <label for="url" class="form-label">${this.UrlTitle}</label> 
                                 <input type="text" class="form-control" id="url" placeholder="https://" />
                             </div>
                             <div class="mb-3">
                                 <label for="desc" class="form-label">${this.UrlDescription}</label>
                                 <input type="text" class="form-control" id="desc" placeholder="${this.Description}" />
                             </div></form>
                                 `,
                        callback(result: any) {
	                        if (result) {
                                const url = (document.getElementById('url') as HTMLInputElement).value,
                                    desc = (document.getElementById('desc') as HTMLInputElement).value;

		                        if (desc !== '' && desc != null) {
			                        replaceSelection(textObj, `[url=${url}]${desc}[/url]`);
		                        } else {
			                        replaceSelection(textObj, `[url]${url}[/url]`);
		                        }
	                        }

                        }
                    });
                }

                break;
            case 'unorderedlist':
                wrapSelection(textObj, '[list][*]', '[/list]');
                break;
            case 'orderedlist':
                wrapSelection(textObj, '[list=1][*]', '[/list]');
                break;
            case 'color':
                wrapSelection(textObj, `[color=${option}]`, '[/color]');
                break;
            case 'font':
                wrapSelection(textObj, `[font=${option}]`, '[/font]');
                break;
            case 'fontsize':
                wrapSelection(textObj, `[size=${option}]`, '[/size]');
                break;
            case 'albumimg':
                replaceSelection(textObj, `[albumimg]${option}[/albumimg]`, true);
                break;
            case 'attach':
                replaceSelection(textObj, `[attach]${option}[/attach]`, true);
                break;
            case 'email':
                bootbox.confirm({
                    title: this.UrlTitle,
                    message: `<form><div class="mb-3">
                  <label for="url" class="form-label">${this.UrlTitle}</label> 
                  <input type="text" class="form-control" id="url" placeholder="https://" />
              </div>
              <div class="mb-3">
                  <label for="desc" class="form-label">${this.UrlDescription}</label>
                  <input type="text" class="form-control" id="desc" placeholder="${this.Description}" />
              </div></form>
                  `,
                    callback(result: any) {
	                    if (result) {
                            const url = (document.getElementById('url') as HTMLInputElement).value,
                                desc = (document.getElementById('desc') as HTMLInputElement).value;

		                    if (desc !== '' && desc != null) {
			                    replaceSelection(textObj, `[email=${url}]${desc}[/email]`);
		                    } else {
			                    replaceSelection(textObj, `[email]${url}[/email]`);
		                    }
	                    }

                    }
                });
                break;
            case 'userlink':
                replaceSelection(textObj, `[userlink]${option}[/userlink]`, true);
                break;
            case 'selectAll':
                textObj.select();
                break;
            case 'cut':
                if (getCurrentSelection(textObj)) {
                    textObj.focus();
                    document.execCommand('cut');
                }
                break;
            case 'copy':
                if (getCurrentSelection(textObj)) {
                    textObj.focus();
                    document.execCommand('copy');
                }
                break;
            case 'paste':
                // the text is pasted at the cursor (or replaces the selection), not added at the end
                navigator.clipboard.readText().then(textFromClipboard => {
	                replaceSelection(textObj, textFromClipboard);
                });
                break;
            default:
                // make custom option
                wrapSelection(textObj, `[${command}]`, `[/${command}]`);
                break;
        }
    }
};


function removeFormat(input: HTMLTextAreaElement): void {
	const selectionStart = input.selectionStart;
	const selectionEnd = input.selectionEnd;

	// only the selection is changed (the same text can be in the message before the selection)
	const replacedText = input.value.substring(selectionStart, selectionEnd).replace(/\[.*?\]/g, '');

	editText(input, selectionStart, selectionEnd, replacedText);

	input.setSelectionRange(selectionStart, selectionStart + replacedText.length);
}

/**
 * Replaces the selection with the text: the inserted text is selected when there was a selection, else the
 * cursor is behind it (or always behind it with keepCursorBehind, e.g. for several attachments in a row).
 */
function replaceSelection(input: HTMLTextAreaElement, replaceString: string, keepCursorBehind = false): void {
	const selectionStart = input.selectionStart;
	const selectionEnd = input.selectionEnd;

	editText(input, selectionStart, selectionEnd, replaceString);

	if (selectionStart !== selectionEnd && !keepCursorBehind) {
		input.setSelectionRange(selectionStart, selectionStart + replaceString.length);
	}
}

function removeFromSelection(input: HTMLTextAreaElement, preString: string, postString: string): void {
	const selectionStart = input.selectionStart;
	const selectionEnd = input.selectionEnd;

	const selectedText = input.value.substring(selectionStart, selectionEnd);

	// the first opening and the last closing tag of the selection are removed (the selection can start
	// or end with other text)
	const preIndex = selectedText.indexOf(preString),
		postIndex = selectedText.lastIndexOf(postString);

	if (preIndex !== -1 && postIndex >= preIndex + preString.length) {
		const replacedText = selectedText.substring(0, preIndex)
			+ selectedText.substring(preIndex + preString.length, postIndex)
			+ selectedText.substring(postIndex + postString.length);

		editText(input, selectionStart, selectionEnd, replacedText);

		input.setSelectionRange(selectionStart, selectionStart + replacedText.length);
	}
}

function wrapSelection(input: HTMLTextAreaElement, preString: string, postString: string): void {
	const selectionStart = input.selectionStart;
	const selectionEnd = input.selectionEnd;

	editText(input, selectionStart, selectionEnd,
		preString + input.value.substring(selectionStart, selectionEnd) + postString);

	if (selectionStart !== selectionEnd) {
		// the formatted text is selected
		input.setSelectionRange(selectionStart, preString.length + postString.length + selectionEnd);
	} else {
		// the cursor is between the tags
		input.setSelectionRange(selectionStart + preString.length, selectionStart + preString.length);
	}

	input.dispatchEvent(new Event('change'));
}


function getCurrentSelection(input: HTMLTextAreaElement): boolean {
	return input.selectionStart !== input.selectionEnd;
}

/**
 * The shortcuts of the BB code editors: Ctrl+B, I, U and Q format the selection, Ctrl+Enter posts.
 */
function handleEditorKeys(e: KeyboardEvent): void {
    const textarea = e.target as HTMLTextAreaElement;

    if (!(textarea instanceof HTMLTextAreaElement) || !textarea.classList.contains('BBCodeEditor')
        || !e.ctrlKey || e.altKey) {
        return;
    }

    if (e.key === 'b' || e.key === 'B') {
        wrapSelection(textarea, '[b]', '[/b]');
    } else if (e.key === 'i' || e.key === 'I') {
        wrapSelection(textarea, '[i]', '[/i]');
    } else if (e.key === 'u' || e.key === 'U') {
        wrapSelection(textarea, '[u]', '[/u]');
    } else if (e.key === 'q' || e.key === 'Q') {
        wrapSelection(textarea, '[quote]', '[/quote]');
    } else if (e.key === 'Enter') {
        // the post button of the dialog, of the quick reply or of the post page
        const button = textarea.closest('.modal')?.querySelector<HTMLElement>('[data-bs-save]')
            ?? (textarea.closest('#quickReply') ? document.querySelector<HTMLElement>('[data-bs-save="quickReply"]') : null)
            ?? document.querySelector<HTMLElement>('[formaction*="PostReply"]');

        button?.click();
    } else {
        return;
    }

    e.preventDefault();
}

/**
 * Shows the number of characters that are left in the footer of the editor (nothing without a limit).
 */
function showCharactersLeft(textarea: HTMLTextAreaElement): void {
    const counter = textarea.closest('.card')?.querySelector<HTMLElement>('[id="editor-Counter"]');

    if (counter) {
        counter.textContent = textarea.maxLength > 0 ? (textarea.maxLength - textarea.value.length).toString() : '';
    }
}

function updateEditorCounter(e: Event): void {
    const textarea = e.target;

    if (textarea instanceof HTMLTextAreaElement && textarea.classList.contains('BBCodeEditor')) {
        showCharactersLeft(textarea);
    }
}
