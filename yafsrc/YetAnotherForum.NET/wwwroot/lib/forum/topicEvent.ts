/**
 * The switches of the event editor of a topic (_TopicEventEditor). The events are delegated, the editor of the edit topic
 * dialog is loaded after the page.
 */
document.addEventListener('change', (event: Event) => {
	const target = event.target as HTMLInputElement;
	const kind = target.dataset?.topicEvent;
	const fields = kind ? target.closest('.topic-event-editor')?.querySelector<HTMLElement>('.topic-event-fields') : null;

	if (!fields) {
		return;
	}

	if (kind === 'add') {
		fields.hidden = !target.checked;
		return;
	}

	// all day: only the dates (the time of the fields is kept as far as possible)
	fields.querySelectorAll<HTMLInputElement>('.topic-event-date').forEach(input => {
		const value = input.value;

		input.type = target.checked ? 'date' : 'datetime-local';

		if (target.checked) {
			input.dataset.time = value.length > 10 ? value.substring(10) : '';
			input.value = value.substring(0, 10);
		} else if (value) {
			input.value = value.substring(0, 10) + (input.dataset.time || 'T00:00');
		}
	});
});
