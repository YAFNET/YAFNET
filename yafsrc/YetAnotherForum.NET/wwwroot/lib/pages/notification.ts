import { filteredList } from '../forum/filteredList';

document.addEventListener('DOMContentLoaded', () => {
	filteredList({
		container: 'notificationsContainer',
		sentinel: 'notificationsLoadMoreSentinel',
		filters: 'notificationFilters',
		rows: ':scope > li:not(#notificationsLoadMoreSentinel)',
		changed: (container, isEmpty) => {
			container.classList.toggle('d-none', isEmpty);
			document.getElementById('notificationsEmpty')?.classList.toggle('d-none', !isEmpty);
		}
	});
});
