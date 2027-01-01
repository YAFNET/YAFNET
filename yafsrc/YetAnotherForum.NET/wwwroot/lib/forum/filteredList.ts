/**
 * The elements of a list with filters that loads more rows while scrolling.
 */
export interface FilteredListOptions {
	/** The id of the list, its data attributes are the address of the rows, the page size and the number of the shown rows. */
	container: string;
	/** The id of the last row, the next page is loaded when it is visible. */
	sentinel: string;
	/** The id of the element with the check boxes of the filters. */
	filters: string;
	/** The rows inside of the list (without the sentinel). */
	rows: string;
	/** Called after the list was loaded again. */
	changed?: (container: HTMLElement, isEmpty: boolean) => void;
}

/**
 * Loads the rows of a list while scrolling, and again when a filter is changed.
 */
export function filteredList(options: FilteredListOptions): void {
	const container = document.getElementById(options.container);
	const sentinel = document.getElementById(options.sentinel);

	if (!container || !sentinel) {
		return;
	}

	const loadMoreUrl = container.dataset.loadMoreUrl;
	const pageSize = parseInt(container.dataset.pageSize || '0', 10);
	const spinner = sentinel.querySelector<HTMLElement>('.spinner-border');
	const filters = document.querySelectorAll<HTMLInputElement>(`#${options.filters} input[type="checkbox"]`);

	let nextPage = 1;
	let loading = false;
	let request = 0;
	let observer: IntersectionObserver | null = null;

	const stop = () => {
		observer?.disconnect();
		observer = null;
		sentinel.classList.add('d-none');
	};

	const observe = () => {
		stop();
		sentinel.classList.remove('d-none');

		observer = new IntersectionObserver(entries => {
			if (entries[0].isIntersecting && !loading) {
				load(nextPage, false);
			}
		}, { rootMargin: '200px' });

		observer.observe(sentinel);
	};

	const getUrl = (page: number) => {
		const values = new URLSearchParams({ pageIndex: page.toString(), size: pageSize.toString() });

		filters.forEach(filter => values.append(filter.name, filter.checked.toString()));

		return `${loadMoreUrl}${loadMoreUrl!.includes('?') ? '&' : '?'}${values}`;
	};

	const load = async (page: number, isReload: boolean) => {
		// a filter that is changed while rows are loaded: only the last answer counts
		const current = ++request;

		loading = true;
		sentinel.classList.remove('d-none');
		spinner?.classList.remove('d-none');

		try {
			const response = await fetch(getUrl(page), { headers: { 'X-Requested-With': 'XMLHttpRequest' } });
			const template = document.createElement('template');

			template.innerHTML = (await response.text()).trim();

			if (current !== request) {
				return;
			}

			const rows = Array.from(template.content.children);

			if (isReload) {
				container.querySelectorAll(options.rows).forEach(row => row.remove());
				options.changed?.(container, rows.length === 0);
			}

			sentinel.before(...rows);
			nextPage = page + 1;

			if (rows.length < pageSize) {
				stop();
			} else if (isReload) {
				observe();
			}
		} catch (error) {
			console.error(error);

			if (current === request) {
				stop();
			}
		} finally {
			if (current === request) {
				loading = false;
				spinner?.classList.add('d-none');
			}
		}
	};

	if (!loadMoreUrl || !pageSize) {
		stop();
		return;
	}

	filters.forEach(filter => filter.addEventListener('change', () => load(0, true)));

	if (parseInt(container.dataset.loadedCount || '0', 10) < pageSize) {
		stop();
	} else {
		observe();
	}
}
