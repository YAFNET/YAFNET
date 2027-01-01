import { filteredList } from '../forum/filteredList';

document.addEventListener('DOMContentLoaded', () => {
	filteredList({
		container: 'activityContainer',
		sentinel: 'activityLoadMoreSentinel',
		filters: 'activityFilters',
		rows: ':scope > .row'
	});
});
