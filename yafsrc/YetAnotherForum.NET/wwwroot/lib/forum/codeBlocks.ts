import { createHighlighter, type HighlightLineDecoration } from '@tanstack/highlight/core';
import { c } from '@tanstack/highlight/languages/c';
import { cpp } from '@tanstack/highlight/languages/cpp';
import { csharp } from '@tanstack/highlight/languages/csharp';
import { css } from '@tanstack/highlight/languages/css';
import { diff } from '@tanstack/highlight/languages/diff';
import { html } from '@tanstack/highlight/languages/html';
import { java } from '@tanstack/highlight/languages/java';
import { js } from '@tanstack/highlight/languages/js';
import { json } from '@tanstack/highlight/languages/json';
import { python } from '@tanstack/highlight/languages/python';
import { scss } from '@tanstack/highlight/languages/scss';
import { shell } from '@tanstack/highlight/languages/shell';
import { sql } from '@tanstack/highlight/languages/sql';
import { vbnet } from '@tanstack/highlight/languages/vbnet';
import { yaml } from '@tanstack/highlight/languages/yaml';

// the languages of the editor (an unknown language is shown as plain text)
const highlighter = createHighlighter({
	languages: [c, cpp, csharp, css, diff, html, java, js, json, python, scss, shell, sql, vbnet, yaml]
});

/**
 * The language names of the bb code ([code=markup]) that have another name in the highlighter.
 */
const languageNames: Record<string, string> = {
	aspnet: 'html',
	basic: 'vbnet',
	git: 'diff',
	javascript: 'js',
	markup: 'html',
	'visual-basic': 'vbnet'
};

const maxHighlightedRanges = 100;

/**
 * Highlights the code blocks ([code=language]) with line numbers, links and a button to copy the code.
 * The colors come from the theme (see code.scss).
 */
export function highlightCode(scope: ParentNode = document): void {
	scope.querySelectorAll<HTMLElement>('pre[class*="language-"]:not([data-highlighted]) > code').forEach(code => {
		const block = code.parentElement as HTMLPreElement;
		const language = /(?:^|\s)language-(\S+)/.exec(block.className)?.[1] ?? '';
		const text = trimCode(code.textContent ?? '');

		// the found words of a search result
		const words = new Set(Array.from(code.querySelectorAll('mark'), mark => mark.textContent ?? ''));

		block.dataset.highlighted = 'true';

		const result = document.createElement('template');

		// the highlighter encodes the code
		result.innerHTML = highlighter.highlightToHtml(text, {
			decorations: parseLines(block.dataset.line),
			lang: languageNames[language] ?? language,
			lineNumbers: true
		});

		code.replaceChildren(...result.content.querySelector('code')!.childNodes);

		linkUrls(code);
		markWords(code, words);
		addCopyButton(block, text);
	});
}

/**
 * Removes the empty lines around the code and the indent all lines have.
 */
function trimCode(text: string): string {
	const lines = text.replace(/\r\n?/g, '\n').replace(/^(?:[ \t]*\n)+/, '').trimEnd().split('\n');

	const indents = lines.filter(line => line.trim() !== '').map(line => /^[ \t]*/.exec(line)![0]);

	let indent = indents[0] ?? '';

	for (const other of indents) {
		while (!other.startsWith(indent)) {
			indent = indent.slice(0, -1);
		}
	}

	return lines.map(line => line.startsWith(indent) ? line.slice(indent.length) : line.trimStart()).join('\n');
}

/**
 * The lines to highlight, e.g. "2-3,7" of [code=csharp;2-3,7].
 */
function parseLines(lines: string | undefined): HighlightLineDecoration[] {
	return (lines ?? '').split(',').slice(0, maxHighlightedRanges).flatMap(part => {
		const range = /^(\d+)(?:-(\d+))?$/.exec(part);

		return range
			? [{ className: 'th-line--highlighted', lines: [Number(range[1]), Number(range[2] ?? range[1])] as const }]
			: [];
	});
}

/**
 * Makes the web addresses in the code clickable.
 */
function linkUrls(code: HTMLElement): void {
	const texts: Text[] = [];
	const walker = document.createTreeWalker(code, NodeFilter.SHOW_TEXT);

	while (walker.nextNode()) {
		texts.push(walker.currentNode as Text);
	}

	texts.forEach(text => {
		const parts: (string | Node)[] = [];
		let end = 0;

		for (const match of text.data.matchAll(/\bhttps?:\/\/[^\s"'<>`{}|\\^]+/gi)) {
			// without the punctuation after the address
			const url = match[0].replace(/[.,:;!?)\]*]+$/, '');

			if (!URL.canParse(url)) {
				continue;
			}

			const link = document.createElement('a');

			link.href = url;
			link.rel = 'nofollow noopener';
			link.textContent = url;

			parts.push(text.data.slice(end, match.index), link);
			end = match.index + url.length;
		}

		if (parts.length > 0) {
			text.replaceWith(...parts, text.data.slice(end));
		}
	});
}

/**
 * Marks the found words of a search result again, the highlighter only gets the text of the code.
 */
function markWords(code: HTMLElement, words: Set<string>): void {
	if (words.size === 0) {
		return;
	}

	const texts: Text[] = [];
	const walker = document.createTreeWalker(code, NodeFilter.SHOW_TEXT);

	while (walker.nextNode()) {
		texts.push(walker.currentNode as Text);
	}

	texts.forEach(text => {
		// the words and the text between them
		const parts = text.data.split(/([\p{L}\p{N}_]+)/u);

		if (!parts.some(part => words.has(part))) {
			return;
		}

		text.replaceWith(...parts.map(part => {
			if (!words.has(part)) {
				return part;
			}

			const mark = document.createElement('mark');

			mark.textContent = part;

			return mark;
		}));
	});
}

/**
 * Adds the button that copies the code, it shows "copied" for a moment.
 */
function addCopyButton(block: HTMLPreElement, text: string): void {
	const texts = document.querySelector<HTMLElement>('.yafnet')?.dataset;
	const title = texts?.textCopy ?? 'Copy to clipboard';

	const container = document.createElement('div');
	const button = document.createElement('button');

	const show = (icon: string, label: string) => {
		button.innerHTML = `<i class="fa ${icon}" aria-hidden="true"></i>`;
		button.title = label;
		button.setAttribute('aria-label', label);
	};

	container.className = 'code-block';

	button.type = 'button';
	button.className = 'btn btn-secondary btn-sm code-block-copy';
	show('fa-copy', title);

	button.addEventListener('click', async () => {
		if (!await copyText(text, button)) {
			return;
		}

		show('fa-check', texts?.textCopied ?? 'Copied');
		setTimeout(() => show('fa-copy', title), 1500);
	});

	block.replaceWith(container);
	container.append(block, button);
}

/**
 * Copies the text, also on a site without https (it has no clipboard API).
 */
async function copyText(text: string, button: HTMLElement): Promise<boolean> {
	try {
		await navigator.clipboard.writeText(text);

		return true;
	} catch {
		const input = document.createElement('textarea');

		input.value = text;
		input.style.position = 'fixed';
		input.style.opacity = '0';

		// next to the button: a dialog keeps the focus inside
		button.after(input);
		input.select();

		// marked as deprecated, but the only way without the clipboard API
		const copied = (document as { execCommand(command: string): boolean }).execCommand('copy');

		input.remove();
		button.focus();

		return copied;
	}
}
