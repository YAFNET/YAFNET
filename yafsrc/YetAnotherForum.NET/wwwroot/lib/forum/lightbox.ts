import Lightbox from '@w8tcha/bs5-lightbox';
import { forumData } from './forumData';

// The lightbox of the images in posts and albums: the icons of the forum and the labels in the language of the user
// (_Layout.cshtml, without them the labels are English)
const icon = (name: string): string => `<i class="fa fa-${name}"></i>`;

Lightbox.defaults = {
	labels: JSON.parse(forumData('lightboxLabels') ?? '{}'),
	size: 'xl',
	icons: {
		close: icon('xmark'),
		previous: icon('chevron-left'),
		next: icon('chevron-right'),
		zoom: icon('magnifying-glass-plus'),
		original: icon('up-right-from-square'),
		download: icon('download'),
		error: icon('circle-exclamation')
	}
};

export default Lightbox;
