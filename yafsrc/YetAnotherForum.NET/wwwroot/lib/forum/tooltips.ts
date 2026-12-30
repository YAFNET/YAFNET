import * as bootstrap from 'bootstrap';

/**
 * Every title attribute is shown as a Bootstrap tooltip instead of the tooltip of the browser, also the ones of
 * dialogs and of rows that are loaded later (no data-bs-toggle and no script is needed).
 *
 * The tooltip belongs to an own element, not to the one with the title: Bootstrap allows only one component per element,
 * a tooltip on the button of a dropdown would break the dropdown.
 *
 * Elements with data-bs-toggle="tooltip" that Bootstrap has initialized have no title attribute, they are not affected.
 */

const originalTitle = 'data-bs-original-title';

/** The element whose title is shown, the title attribute is removed as long (the browser would show it too). */
interface ActiveTitle {
	element: HTMLElement;
	observer: MutationObserver;
	/** the attributes that are only set as long as the title is removed */
	addedLabel?: string;
	addedDescription?: string;
	hide?: () => void;
	update?: () => void;
}

let active: ActiveTitle | undefined;

/**
 * Whether the title can be shown. The title of a frame is its name for screen readers.
 */
function hasTitle(element: Element | null): element is HTMLElement {
	return element instanceof HTMLElement && !(element instanceof HTMLIFrameElement) && element.title.trim() !== '';
}

/**
 * Html that was loaded after the page, the tooltip is not initialized; it is used like one of Bootstrap.
 */
function isTooltip(element: HTMLElement): boolean {
	return element.dataset.bsToggle === 'tooltip';
}

/**
 * An open menu or list is not covered by the tooltip of its button.
 */
function isOpenMenu(element: HTMLElement): boolean {
	return element.dataset.bsToggle === 'dropdown' && element.getAttribute('aria-expanded') === 'true';
}

function showTooltip(current: ActiveTitle, title: string): void {
	const { element } = current;

	current.hide?.();

	if (isOpenMenu(element)) {
		return;
	}

	const host = document.createElement('span');
	document.body.append(host);

	// the options of a tooltip that is not initialized (e.g. html that was loaded later)
	const options = isTooltip(element) ? element.dataset : {};

	const tooltip = new bootstrap.Tooltip(host, {
		title,
		trigger: 'manual',
		// does not cover the buttons next to the element while it is hidden
		customClass: 'pe-none',
		html: options.bsHtml === 'true',
		placement: (options.bsPlacement ?? 'top') as bootstrap.Tooltip.PopoverPlacement,
		// the tooltip is placed at the element with the title
		popperConfig: (config: any) => ({
			...config,
			modifiers: [
				...config.modifiers,
				{
					name: 'titleReference',
					enabled: true,
					phase: 'beforeRead',
					fn: () => { },
					effect: ({ state }: any) => {
						state.elements.reference = element;
					}
				}
			]
		})
	});

	host.addEventListener('hidden.bs.tooltip', () => {
		tooltip.dispose();
		host.remove();
	});

	tooltip.show();

	// the title was the description of the element
	const id = host.getAttribute('aria-describedby');

	if (id && !element.hasAttribute('aria-describedby')) {
		element.setAttribute('aria-describedby', id);
		current.addedDescription = id;
	}

	current.update = () => tooltip.update();

	current.hide = () => {
		current.hide = current.update = undefined;

		if (current.addedDescription && element.getAttribute('aria-describedby') === current.addedDescription) {
			element.removeAttribute('aria-describedby');
		}

		current.addedDescription = undefined;
		tooltip.hide();
	};
}

/**
 * Moves the title out of the title attribute, an element without a text keeps its name for screen readers.
 */
function takeTitle(current: ActiveTitle): string {
	const { element } = current;
	const title = element.title;

	element.setAttribute(originalTitle, title);
	element.removeAttribute('title');

	const label = element.getAttribute('aria-label');

	if ((label === null || label === current.addedLabel) && !element.textContent?.trim()) {
		element.setAttribute('aria-label', title);
		current.addedLabel = title;
	}

	return title;
}

function deactivate(): void {
	if (!active) {
		return;
	}

	const { element, observer, addedLabel, hide } = active;

	active = undefined;
	observer.disconnect();
	hide?.();

	if (addedLabel !== undefined && element.getAttribute('aria-label') === addedLabel) {
		element.removeAttribute('aria-label');
	}

	// a tooltip that was initialized in the meantime keeps the title
	if (bootstrap.Tooltip.getInstance(element)) {
		return;
	}

	// a title that a script has just set is newer
	if (!element.hasAttribute('title')) {
		element.title = element.getAttribute(originalTitle) ?? '';
	}

	element.removeAttribute(originalTitle);
}

function activate(element: HTMLElement): void {
	deactivate();

	const current: ActiveTitle = {
		element,
		observer: new MutationObserver(() => {
			if (!element.isConnected) {
				// the element was replaced or removed
				deactivate();
			} else if (element.title.trim()) {
				// a script changed the title (e.g. "copied")
				showTooltip(current, takeTitle(current));
			}
		})
	};

	active = current;

	const title = takeTitle(current);

	current.observer.observe(element, { attributes: true, attributeFilter: ['title'] });
	current.observer.observe(document.body, { childList: true, subtree: true });

	showTooltip(current, title);
}

/**
 * Shows the title attributes of the page as Bootstrap tooltips; only once while the page is open (forumExtensions).
 */
export function initTooltips(): void {
	// the tooltips of the page with their own options (e.g. data-bs-html)
	document.querySelectorAll<HTMLElement>('[data-bs-toggle="tooltip"]').forEach(element => new bootstrap.Tooltip(element));

	document.addEventListener('pointerover', event => {
		const target = event.target as Element;
		const element = target.closest(`[title], [${originalTitle}]`);

		if (active && element === active.element) {
			return;
		}

		// a tap on a link or button is a click, not a question what it does (iOS would also ignore the first tap),
		// except a button that is only there for its tooltip (e.g. the help of a setting in a dialog)
		if (!hasTitle(element) || event.pointerType === 'touch' && !isTooltip(element) && target.closest('a, button, input, select, textarea, label, [onclick]')) {
			deactivate();
			return;
		}

		activate(element);
	});

	// the pointer left the page
	document.documentElement.addEventListener('pointerleave', event => {
		if (event.pointerType !== 'touch') {
			deactivate();
		}
	});

	// only the focus of the keyboard, not of a click; the tooltip would cover the list of a select or the text above a field
	document.addEventListener('focusin', event => {
		const element = event.target as Element;

		if (hasTitle(element) && element.matches(':focus-visible:not(input, select, textarea)')) {
			activate(element);
		}
	});

	document.addEventListener('focusout', event => {
		if (active?.element === event.target) {
			deactivate();
		}
	});

	// the click does what the tooltip says, the title stays away until the pointer leaves the element
	document.addEventListener('pointerdown', event => {
		if (event.pointerType !== 'touch' && active?.element.contains(event.target as Node) && !isTooltip(active.element)) {
			active.hide?.();
		}
	}, true);

	document.addEventListener('show.bs.dropdown', () => active?.hide?.());

	document.addEventListener('keydown', event => {
		if (event.key === 'Escape') {
			active?.hide?.();
		}
	});

	document.addEventListener('scroll', () => active?.update?.(), { capture: true, passive: true });
}
