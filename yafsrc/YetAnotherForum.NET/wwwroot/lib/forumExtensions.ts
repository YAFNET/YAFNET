// JS Dependencies: Popper, Bootstrap
import '@popperjs/core';
import * as bootstrap from 'bootstrap';
import * as Notifications from './forum/notifications';
import Notify from '@w8tcha/bootstrap-notify';

import * as bootbox from '@w8tcha/bootbox';
import './forum/bootstrap-touchspin';
import './forum/hoverCard';
import 'long-press-event';
import './forum/paging';
import './forum/modals';
import './forum/topicEvent';
import './forum/notificationHub';
import './forum/contextMenu';
import './forum/achievements';
import './forum/offline';
import { highlightCode } from './forum/codeBlocks';
import { initRelativeTimes } from './forum/relativeTime';
import { initTooltips } from './forum/tooltips';

const _global = (window /* browser */ || global /* node */) as any;

_global.bootstrap = bootstrap;
_global.Notify = Notify;
_global.bootbox = bootbox;
_global.highlightCode = highlightCode;

// Generic Functions
document.addEventListener('DOMContentLoaded', () => {
	// the relative times (e.g. "5 minutes ago") are updated without a reload
	initRelativeTimes();

	// the tooltips of the page, all title attributes are shown as Bootstrap tooltips
	initTooltips();

	highlightCode();

	// handle scroll position on form submit
	document.querySelectorAll<HTMLButtonElement>('button[type="submit"]').forEach(button => {
		// data-scroll-top: the next page is another one and starts at the top
		if (button.closest('form') && !button.hasAttribute('data-scroll-top')) {
			button.addEventListener('click', handleSubmit);
		};
	});

	function handleSubmit() {
		sessionStorage.setItem('scrollPosition', window.scrollY.toString());
	}

	const scrollPosition = sessionStorage.getItem('scrollPosition');

	if (scrollPosition) {
		const pos = parseInt(scrollPosition);

		if (pos > 0) {
			sessionStorage.removeItem('scrollPosition');
			window.scrollTo({ top: pos, behavior: 'instant' });
		}
	}

	const loginButton = document.querySelector<HTMLElement>('a.btn-login,input.btn-login, .btn-spinner')!;
    if (loginButton) {
        loginButton.addEventListener('click', () => {
            // a form that the browser does not send keeps its button (it stayed disabled, the form could not be sent again)
            const form = (loginButton as HTMLButtonElement).form;

            // offline the post page keeps the text instead of sending it (see drafts.ts)
            if (form && !form.checkValidity() || !navigator.onLine) {
                return;
            }

            // the button itself (the click can be on its icon)
            loginButton.innerHTML = "<span class='spinner-border spinner-border-sm' role='status' aria-hidden='true'></span> Loading...";
            loginButton.classList.add('disabled');
        });
    }

    document.querySelectorAll<HTMLElement>('.dropdown-menu a.dropdown-toggle').forEach(menu => {
	    menu.addEventListener('click', (event: Event) => {
		    const $el = menu as HTMLElement;
		    const $subMenu = $el.nextElementSibling as HTMLElement;

		    document.querySelectorAll<HTMLElement>('.dropdown-menu .show').forEach(dropDownMenu => {
			    dropDownMenu.classList.remove('show');
		    });

		    if ($subMenu) {
			    $subMenu.classList.add('show');

			    // open the sub menu on the side with enough space (the user menu is at the right edge)
			    const itemRect = $el.getBoundingClientRect();
			    const subMenuWidth = $subMenu.offsetWidth;
			    const viewportWidth = document.documentElement.clientWidth;

			    const fitsRight = itemRect.right - 4 + subMenuWidth <= viewportWidth;
			    const fitsLeft = itemRect.left + 4 - subMenuWidth >= 0;

			    // right-to-left languages: the menu starts at the right edge of the item, and opens to the left first
			    const rtl = document.documentElement.dir === 'rtl';

			    if (fitsRight && !(rtl && fitsLeft)) {
				    $subMenu.style.top = `${$el.offsetTop - 10}px`;
				    $subMenu.style.left = `${(rtl ? subMenuWidth : $el.offsetWidth) - 4}px`;
			    } else if (fitsLeft) {
				    $subMenu.style.top = `${$el.offsetTop - 10}px`;
				    $subMenu.style.left = `${4 - (rtl ? $el.offsetWidth : subMenuWidth)}px`;
			    } else {
				    // no space on either side (small screens), open below the item
				    $subMenu.style.top = `${$el.offsetTop + $el.offsetHeight}px`;
				    $subMenu.style.left = '0px';
			    }
		    }

		    event.stopPropagation();
	    });
    });

    // Notify dropdown
    const dropdownNotify = document.querySelector('.dropdown-notify');
    if (dropdownNotify) {
        dropdownNotify.addEventListener('show.bs.dropdown', () => {
            Notifications.getNotifyData(5);
        });
    }

    document.querySelectorAll<HTMLElement>('.attachedImage').forEach(imageLink => {
	    var parentNode = (imageLink.parentNode as HTMLElement);
        const messageId = parentNode?.id as string;

        imageLink.setAttribute('data-gallery', `gallery-${messageId}`);
    });

    const scrollToTopBtn = document.querySelector<HTMLButtonElement>('.btn-scroll');
    const rootElement = document.documentElement;

    if (scrollToTopBtn) {
	    function handleScroll(): void {
		    const scrollTotal = rootElement.scrollHeight - rootElement.clientHeight;
		    if ((rootElement.scrollTop / scrollTotal) > 0.15) {
			    // Show button
			    scrollToTopBtn!.classList.add('show-btn-scroll');
		    } else {
			    // Hide button
			    scrollToTopBtn!.classList.remove('show-btn-scroll');
		    }
	    }

	    function scrollToTop(e: Event): void {
		    e.preventDefault();

		    // Scroll to top logic
		    rootElement.scrollTo({
			    top: 0,
			    behavior: 'smooth'
		    });
	    }

	    scrollToTopBtn.addEventListener('click', scrollToTop);
	    document.addEventListener('scroll', handleScroll);
    }
});
