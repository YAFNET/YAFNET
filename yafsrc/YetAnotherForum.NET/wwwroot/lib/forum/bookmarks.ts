/**
 * The bookmark buttons of the posts: a click bookmarks the post or removes its bookmark (the My Bookmarks page
 * lists the bookmarked posts).
 */
interface BookmarkInfo {
	bookmarked: boolean;
	text: string;
	message: string;
}

function token(): string {
	return document.querySelector<HTMLInputElement>('input[name="__RequestVerificationToken"]')?.value ?? '';
}

function toggle(button: HTMLButtonElement): void {
	if (button.disabled) {
		return;
	}

	button.disabled = true;

	fetch(button.dataset.bookmarkUrl!, {
		method: 'POST',
		headers: {
			'Accept': 'application/json',
			'RequestVerificationToken': token()
		}
	}).then(response => {
		if (!response.ok) {
			throw new Error(response.statusText);
		}

		return response.json() as Promise<BookmarkInfo>;
	}).then(info => {
		button.classList.toggle('active', info.bookmarked);
		button.setAttribute('aria-pressed', info.bookmarked ? 'true' : 'false');
		button.setAttribute('aria-label', info.text);
		button.title = info.text;

		const icon = button.querySelector('i');

		icon?.classList.toggle('fas', info.bookmarked);
		icon?.classList.toggle('far', !info.bookmarked);
	}).catch(() => {
		// the state stays
	}).finally(() => {
		button.disabled = false;
	});
}

/**
 * Starts the bookmark buttons (a click on a button that is added later, e.g. by the real-time updates, works too).
 */
export function initBookmarks(): void {
	document.addEventListener('click', (event: MouseEvent) => {
		const button = (event.target as HTMLElement).closest<HTMLButtonElement>('button[data-bookmark-url]');

		if (button) {
			event.preventDefault();
			toggle(button);
		}
	});
}
