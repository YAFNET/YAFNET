import * as bootstrap from 'bootstrap';
import * as Utilities from '../forum/utilities';

import {serializeForm} from './formSerialize';

const _global = (window /* browser */ || global /* node */) as any;

document.addEventListener('DOMContentLoaded',
	() => {
		var placeholderElement = (document.getElementById('modal-placeholder') as HTMLDivElement);

		if (placeholderElement) {
			document.querySelectorAll<HTMLElement>('button[data-bs-toggle="ajax-modal"],a[data-bs-toggle="ajax-modal"]').forEach(
				button => {
					button.addEventListener('click',
						(event) => {
							event.preventDefault();
							const url = button.dataset.url!;

							fetch(url).then(res => res.text()).then(data => {
								placeholderElement.innerHTML = data;

								loadModal(_global.dialog = new bootstrap.Modal(placeholderElement.querySelector('.modal')!),
									placeholderElement);
							}).catch(error => {
								console.log(error);
							});
						});
				});
		}

		if (document.querySelector('[data-bs-save="quickReply"]') !== null) {
			const replyButton = document.querySelector<HTMLButtonElement>('[data-bs-save="quickReply"]') as HTMLButtonElement;
			const replyButtonHtml = replyButton.innerHTML;

			// the button is usable again when the reply was not saved (e.g. the flood delay)
			const resetReplyButton = () => {
				replyButton.innerHTML = replyButtonHtml;
				replyButton.classList.remove('disabled');
			};

			replyButton.addEventListener('click', (event) => {
				event.preventDefault();

				const form = document.getElementById('quickReply')?.querySelector('form') as HTMLFormElement;
				const actionUrl = form.action;

				// an empty reply is not sent (the browser shows the hint of the required field)
				form.classList.add('was-validated');

				if (!form.checkValidity()) {
					form.reportValidity();
					return;
				}

				replyButton.innerHTML =
					`<span class='spinner-border spinner-border-sm me-1' role='status' aria-hidden='true'></span>${replyButtonHtml}`;
				replyButton.classList.add('disabled');

				const formData = serializeForm(form);

				fetch(actionUrl, {
					method: 'POST',
					body: formData,
					headers: {
						'Accept': 'application/json',
						'Content-Type': 'application/json;charset=utf-8',
						'RequestVerificationToken': (document.querySelector('input[name="__RequestVerificationToken"]') as HTMLInputElement).value
					}
				}).then(res => res.json())
					.then((response: any) => {
						if (response?.messageType) {
							_global.showModalNotify(response.messageType, response.message, '#quickReply form');
							resetReplyButton();
						} else if (typeof response === 'string' && response) {
							// the link to the new post
							window.location.href = response;
						} else {
							window.location.href = window.location.pathname + window.location.search;
						}
					}).catch(() => {
						resetReplyButton();
					});
			});
		}
	});
function loadModal(modal: any, placeholderElement: HTMLDivElement) {
	// the dialog content is loaded after the page, the tooltips (e.g. the help of the info buttons) are not initialized yet
	const toolTips = Array.from(placeholderElement.querySelectorAll<HTMLElement>('[data-bs-toggle="tooltip"]'))
		.map(toolTip => new bootstrap.Tooltip(toolTip));

	modal._element.addEventListener('hidden.bs.modal', () => {
		toolTips.forEach(toolTip => toolTip.dispose());
	});

	modal.show();

	// the draft of a quick reply dialog (the script of the post pages)
	_global.initDrafts?.(placeholderElement);

	modal._element.addEventListener('shown.bs.modal', (event: Event) => {
		const target = event.target as HTMLElement;

		if (target.id === 'LoginBox') {
			Utilities.togglePassword();

			const form = document.querySelector('.modal.show')?.querySelector('form') as HTMLFormElement;
			form.addEventListener('submit', (e: Event) => {
				if (!form.checkValidity()) {
					e.preventDefault();
					e.stopPropagation();
				}

				form.classList.add('was-validated');
			}, false);
		} else {
			_global.dialogFunctions(event);
		}
	});

	if (placeholderElement.querySelector('[data-bs-save="modal"]')) {
		placeholderElement.querySelector('[data-bs-save="modal"]')!.addEventListener('click',
			(event) => {
				event.preventDefault();

				const form = document.querySelector('.modal.show')!.querySelector('form') as HTMLFormElement;
				const actionUrl = form.action;

				const formData = serializeForm(form);

				fetch(actionUrl, {
						method: 'POST',
						body: formData,
						headers: {
							'Accept': 'application/json',
							'Content-Type': 'application/json;charset=utf-8',
							'RequestVerificationToken': (document.querySelector('input[name="__RequestVerificationToken"]') as HTMLInputElement).value
						}
					}).then(res => res.json())
					.then((response: any) => {
						if (response) {
							if (response.messageType) {
								_global.showModalNotify(response.messageType, response.message, '.modal.show form');
							} else {
								window.location.href = response;
							}
						} else {
							window.location.href = window.location.pathname + window.location.search;
						}
					});
			});
	}

	if (placeholderElement.querySelector('[data-bs-save="editModal"]')) {
		// the Enter key saves like the button (the browser would leave the page and show the answer of the api)
		placeholderElement.querySelector('form')?.addEventListener('submit', (event) => {
			event.preventDefault();

			placeholderElement.querySelector<HTMLButtonElement>('[data-bs-save="editModal"]')!.click();
		});

		placeholderElement.querySelector('[data-bs-save="editModal"]')!.addEventListener('click',
			(event) => {
				event.preventDefault();
				event.stopPropagation();

				const form = document.querySelector('.modal.show')?.querySelector('form') as HTMLFormElement;
				const actionUrl = form.action;

				form.classList.add('was-validated');

				if (!form.checkValidity()) {
					return;
				}

				const formData = serializeForm(form);

				fetch(actionUrl,
						{
							method: 'POST',
							body: formData,
							headers: {
								'Accept': 'application/json',
								'Content-Type': 'application/json;charset=utf-8',
								'RequestVerificationToken': (document.querySelector(
									'input[name="__RequestVerificationToken"]') as HTMLInputElement).value
							}
						}).then(res => res.json())
					.then(response => {
						if (response) {
							if (response.messageType) {
								_global.showModalNotify(response.messageType, response.message, '.modal.show form');
							} else {
								window.location.href = response;
							}
						} else {
							window.location.href = window.location.pathname + window.location.search;
						}
					}).catch(() => {
						window.location.href = window.location.pathname + window.location.search;
					});
			});
	}

	if (placeholderElement.querySelector('[data-bs-save="importModal"]')) {
		placeholderElement.querySelector('[data-bs-save="importModal"]')!.addEventListener('click',
			(event) => {
				event.preventDefault();
				event.stopPropagation();

				var form = document.querySelector('.modal.show')!.querySelector<HTMLFormElement>('form')!;
				const actionUrl = form.action,
					formData = new FormData(),
					fileInput = (document.getElementById('Import') as HTMLInputElement)!;

				if (fileInput.files) {
					formData.append('file', fileInput.files[0]);

					// the other fields of the dialog (e.g. the options of the logo upload)
					new FormData(form).forEach((value, key) => {
						if (key !== fileInput.name && key !== 'IsValid' && typeof value === 'string') {
							formData.append(key, value);
						}
					});

					fetch(actionUrl,
							{
								method: 'POST',
								body: formData,
								headers: {
									'RequestVerificationToken': document.querySelector<HTMLInputElement>('input[name="__RequestVerificationToken"]')!.value
								}
							}).then(res => res.json())
						.then(response => {
							if (response) {
								if (response.messageType) {
									_global.showModalNotify(response.messageType, response.message, '.modal.show form');
								} else {
									window.location.href = response;
								}
							} else {
								window.location.href = window.location.pathname + window.location.search;
							}
						}).catch(() => {
							window.location.href = window.location.pathname + window.location.search;
						});
				}
			});
	}
}