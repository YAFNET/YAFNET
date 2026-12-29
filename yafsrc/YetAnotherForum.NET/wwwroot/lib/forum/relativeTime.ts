/**
 * Relative times (e.g. "5 minutes ago") that are updated without a page reload.
 *
 * The server renders them as <abbr class="timeago" data-time="ISO 8601 UTC">text</abbr>
 * (DateTimeHelper.ToTimeAgoHtml); when the board shows relative times the layout passes the texts of the
 * language and the server time (data-relative-time). The texts and steps are the same as
 * DateTimeHelper.ToRelativeTime on the server, the text doesn't change when the browser takes over.
 */

import { forumData } from './forumData';

/**
 * The texts of the page RELATIVE_TIME and the server time (now).
 */
export interface RelativeTimeTexts {
	now: string;
	NOW: string;
	PAST: string;
	FUTURE: string;
	S: string;
	SS: string;
	M: string;
	MM: string;
	H: string;
	HH: string;
	D: string;
	DD: string;
	MO: string;
	MOMO: string;
	Y: string;
	YY: string;
}

const second = 1000,
	minute = 60 * second,
	hour = 60 * minute,
	day = 24 * hour,
	month = 30 * day;

const selector = 'abbr.timeago[data-time]';

function formatWith(text: string, value: number | string): string {
	return text.split('{0}').join(String(value));
}

/**
 * Formats the time span like DateTimeHelper.ToRelativeTime.
 * @param diff now minus the time in milliseconds (negative for a time in the future)
 * @param texts the texts of the language
 */
export function formatRelativeTime(diff: number, texts: RelativeTimeTexts): string {
	if (diff === 0) {
		return texts.NOW;
	}

	const span = Math.abs(diff),
		days = Math.floor(span / day);

	let text: string;

	if (span < minute) {
		const seconds = Math.floor(span / second);
		text = seconds === 1 ? texts.S : formatWith(texts.SS, seconds);
	} else if (span < 2 * minute) {
		text = texts.M;
	} else if (span < 45 * minute) {
		text = formatWith(texts.MM, Math.floor(span / minute));
	} else if (span < 90 * minute) {
		text = texts.H;
	} else if (span < 24 * hour) {
		text = formatWith(texts.HH, Math.floor(span / hour));
	} else if (span < 48 * hour) {
		text = texts.D;
	} else if (span < 30 * day) {
		text = formatWith(texts.DD, days);
	} else if (span < 12 * month) {
		text = Math.floor(days / 30) <= 1 ? texts.MO : formatWith(texts.MOMO, Math.floor(days / 30));
	} else {
		text = Math.floor(days / 365) <= 1 ? texts.Y : formatWith(texts.YY, Math.floor(days / 365));
	}

	return formatWith(diff < 0 ? texts.FUTURE : texts.PAST, text);
}

/**
 * Creates the element of a time for html that is built in the browser (the same as the server renders),
 * the text is updated when the board shows relative times.
 * @param time the time (ISO 8601)
 * @param html the text the server sent (the relative time or the formatted date, it can contain html)
 * @param title the tooltip (the formatted date)
 */
export function createTimeAgo(time: string, html: string, title?: string): HTMLElement {
	const abbr = document.createElement('abbr');

	abbr.className = 'timeago';
	abbr.dataset.time = time;
	abbr.innerHTML = html;

	if (title) {
		abbr.title = title;
	}

	return abbr;
}

/**
 * Updates the relative times of the page, also the ones that are added later (live updates, dialogs,
 * paging); only once while the page is open (forumExtensions).
 */
export function initRelativeTimes(): void {
	const json = forumData('relativeTime');

	if (!json) {
		// the board shows the dates
		return;
	}

	let texts: RelativeTimeTexts;

	try {
		texts = JSON.parse(json) as RelativeTimeTexts;
	} catch {
		return;
	}

	// the times are calculated with the clock of the server (the clock of the browser can be wrong),
	// compared with the time the page arrived (not now: the loading time of the page is no difference of the clocks)
	const serverNow = Date.parse(texts.now),
		navigation = performance.getEntriesByType('navigation')[0] as PerformanceNavigationTiming | undefined,
		received = navigation?.responseStart ? performance.timeOrigin + navigation.responseStart : Date.now(),
		offset = Number.isNaN(serverNow) ? 0 : serverNow - received;

	let timer: number | undefined;

	// updates the elements, returns the smallest time span (to know when the texts change next)
	const update = (elements: Iterable<HTMLElement>): number => {
		const now = Date.now() + offset;
		let youngest = Number.POSITIVE_INFINITY;

		for (const element of elements) {
			const time = Date.parse(element.dataset.time ?? '');

			if (Number.isNaN(time)) {
				continue;
			}

			const text = formatRelativeTime(now - time, texts);

			if (element.textContent !== text) {
				element.textContent = text;
			}

			youngest = Math.min(youngest, Math.abs(now - time));
		}

		return youngest;
	};

	// seconds change every second, minutes and hours less often
	const delayFor = (youngest: number): number => {
		if (youngest < minute) {
			return second;
		}

		if (youngest < hour) {
			return 10 * second;
		}

		return youngest < 2 * day ? minute : 10 * minute;
	};

	const schedule = (youngest: number) => {
		window.clearTimeout(timer);
		timer = undefined;

		if (document.hidden || youngest === Number.POSITIVE_INFINITY) {
			return;
		}

		timer = window.setTimeout(tick, delayFor(youngest));
	};

	const tick = () => schedule(update(document.querySelectorAll<HTMLElement>(selector)));

	// a hidden tab is not updated, it is updated when it is shown again
	document.addEventListener('visibilitychange', () => {
		if (document.hidden) {
			window.clearTimeout(timer);
			timer = undefined;
		} else {
			tick();
		}
	});

	// times that are added later get the current text (the html could be older) and can need updates sooner
	new MutationObserver(mutations => {
		const added: HTMLElement[] = [];

		for (const mutation of mutations) {
			mutation.addedNodes.forEach(node => {
				if (!(node instanceof HTMLElement)) {
					return;
				}

				if (node.matches(selector)) {
					added.push(node);
				}

				added.push(...node.querySelectorAll<HTMLElement>(selector));
			});
		}

		if (added.length && update(added) < Number.POSITIVE_INFINITY) {
			tick();
		}
	}).observe(document.body, { childList: true, subtree: true });

	tick();
}
