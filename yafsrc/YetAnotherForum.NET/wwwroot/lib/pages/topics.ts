import * as bootstrap from 'bootstrap';
import { fetchHtml, highlight, onPostPublished, toElements, withParams } from '../forum/liveUpdates';
import { forumData } from '../forum/forumData';

const _global = (window /* browser */ || global /* node */) as any;

function initTopicRowWidgets(
	scope: ParentNode,
	iconLegendContent: string): void {
	scope.querySelectorAll<HTMLElement>('[data-bs-toggle="tooltip"]').forEach(el => {
		new bootstrap.Tooltip(el);
	});

	scope.querySelectorAll<HTMLElement>('.topic-icon-legend-popvover').forEach(el => {
		new bootstrap.Popover(el, {
			html: true,
			content: iconLegendContent,
			trigger: 'focus'
		});
	});
}

/**
 * The button of a read topic marks it as unread: the row shows the topic as unread (icon, bar and badge of the new posts),
 * opening the topic later jumps to its first post. A click on a row that is added later works too.
 * @param button The button of the row.
 */
function markUnread(button: HTMLButtonElement): void {
	if (button.disabled) {
		return;
	}

	button.disabled = true;

	fetch(button.dataset.markUnreadUrl!, {
		method: 'POST',
		headers: {
			'Accept': 'application/json',
			'RequestVerificationToken': document.querySelector<HTMLInputElement>('input[name="__RequestVerificationToken"]')?.value ?? ''
		}
	}).then(response => {
		if (!response.ok) {
			throw new Error(response.statusText);
		}

		const row = button.closest<HTMLElement>('[data-topic-id]');

		row?.querySelector('.topic-icon-legend-popvover .fa-stack-2x')?.classList.replace('text-secondary', 'text-success');

		row?.classList.add('topic-unread');

		const title = row?.querySelector('.topic-title');

		if (title && !row?.querySelector('.topic-new-badge')) {
			const badge = document.createElement('span');

			badge.className = 'badge text-bg-success topic-new-badge';
			badge.textContent = button.dataset.newText ?? '';
			title.after(badge);
		}

		bootstrap.Tooltip.getInstance(button)?.dispose();
		button.remove();
	}).catch(() => {
		// the topic stays read
		button.disabled = false;
	});
}

document.addEventListener('click', (event: MouseEvent) => {
	const button = (event.target as HTMLElement).closest<HTMLButtonElement>('button[data-mark-unread-url]');

	if (button) {
		event.preventDefault();
		markUnread(button);
	}
});

document.addEventListener('DOMContentLoaded', () => {
	const container = document.getElementById('topicsContainer') as HTMLDivElement;
	const sentinel = document.getElementById('topicsLoadMoreSentinel') as HTMLDivElement;

	if (!container || !sentinel) {
		return;
	}

	const iconLegendContent = container.dataset.iconLegendContent || '';

	initTopicRowWidgets(container, iconLegendContent);

	initLiveTopics(container, iconLegendContent);

	const loadMoreUrl = container.dataset.loadMoreUrl;
	const pageSize = parseInt(container.dataset.pageSize || '0', 10);
	const show = parseInt(container.dataset.show || '0', 10);
	const mode = container.dataset.mode;
	const total = parseInt(container.dataset.total || '0', 10);
	let loadedCount = parseInt(container.dataset.loadedCount || '0', 10);

	if (!loadMoreUrl || !pageSize || loadedCount >= total) {
		sentinel.remove();
		return;
	}

	let nextPage = parseInt(container.dataset.nextPage || '1', 10);
	let loading = false;

	const spinner = sentinel.querySelector<HTMLElement>('.spinner-border');

	const observer = new IntersectionObserver(entries => {
		if (entries[0].isIntersecting && !loading) {
			loadMore();
		}
	}, { rootMargin: '200px' });

	observer.observe(sentinel);

	function loadMore(): void {
		loading = true;
		spinner?.classList.remove('d-none');

		const separator = loadMoreUrl!.includes('?') ? '&' : '?';
		const modeParam = mode !== undefined ? `&mode=${mode}` : '';
		const url = `${loadMoreUrl}${separator}pageIndex=${nextPage}&show=${show}&size=${pageSize}${modeParam}`;

		fetch(url, { headers: { 'X-Requested-With': 'XMLHttpRequest' } })
			.then(res => res.text())
			.then(html => {
				spinner?.classList.add('d-none');
				loading = false;

				if (!html.trim()) {
					observer.disconnect();
					sentinel.remove();
					return;
				}

				const template = document.createElement('template');
				template.innerHTML = html.trim();

				// a topic can already be shown (the real-time updates moved it up)
				const newRows = (Array.from(template.content.children) as HTMLElement[])
					.filter(row => !row.dataset.topicId || !container.querySelector(`[data-topic-id="${row.dataset.topicId}"]`));

				newRows.forEach(row => sentinel.parentElement!.insertBefore(row, sentinel));
				newRows.forEach(row => initTopicRowWidgets(row, iconLegendContent));

				nextPage++;
				loadedCount += newRows.length;

				if (newRows.length === 0 || loadedCount >= total) {
					observer.disconnect();
					sentinel.remove();
				}
			})
			.catch(error => {
				console.error(error);
				spinner?.classList.add('d-none');
				loading = false;
				observer.disconnect();
			});
	}
});

/**
 * Real-time updates: the topics of the first page are loaded again when a post is published,
 * a new (or answered) topic moves to the top of the list.
 */
function initLiveTopics(
	container: HTMLElement,
	iconLegendContent: string): void {
	const liveUrl = container.dataset.liveUrl;

	if (!liveUrl || forumData('liveUpdates') !== 'true') {
		return;
	}

	// the topic list of a forum shows only its topics, my topics the topics of all forums
	const forumId = container.dataset.forumId ? parseInt(container.dataset.forumId, 10) : undefined;

	onPostPublished(async posts => {
		const result = await fetchHtml(withParams(liveUrl, {
			page: 0,
			show: container.dataset.show,
			size: container.dataset.pageSize,
			mode: container.dataset.mode
		}));

		if (!result) {
			return;
		}

		const rows = toElements(result.html).filter(row => row.dataset.topicId);

		if (rows.length === 0) {
			return;
		}

		// the rows of the head are replaced, the rows further down (loaded by scrolling) stay
		rows.forEach(row => {
			container.querySelectorAll(`[data-topic-id="${row.dataset.topicId}"]`).forEach(old => old.remove());
		});

		// "no topics" placeholder
		container.querySelectorAll(':scope > p.text-center, :scope > .alert').forEach(element => element.remove());

		const first = container.querySelector(':scope > [data-topic-id]')
			?? document.getElementById('topicsLoadMoreSentinel');

		rows.forEach(row => {
			if (first) {
				container.insertBefore(row, first);
			} else {
				container.appendChild(row);
			}

			initTopicRowWidgets(row, iconLegendContent);
		});

		const changed = new Set(posts.map(post => post.topicId.toString()));

		rows.filter(row => changed.has(row.dataset.topicId!)).forEach(row => highlight(row));
	}, post => forumId === undefined || post.forumId === forumId);
}

_global.initTopicRowWidgets = initTopicRowWidgets;
