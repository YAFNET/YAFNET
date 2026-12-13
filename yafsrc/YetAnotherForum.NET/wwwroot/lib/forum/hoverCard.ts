import * as bootstrap from 'bootstrap';

const _global = (window /* browser */ || global /* node */) as any;

/**
 * The user info of the card (api/UserInfo/GetUserInfo): the texts are html encoded by the server, the medals and the
 * achievements are html.
 */
interface UserCardInfo {
	name?: string;
	realName?: string;
	avatar?: string;
	location?: string;
	rank?: string;
	interests?: string;
	joined?: string;
	homePage?: string;
	medals?: string;
	posts?: string;
	postsText?: string;
	points?: string;
	pointsText?: string;
	online?: boolean;
	statusText?: string;
	achievements?: string;
	achievementPoints?: string;
}

/**
 * The placeholder while the card is loaded (the size of a small card, the popover doesn't jump much).
 */
const loadingContent = '<div class="user-card-popup user-card-loading" aria-busy="true">'
	+ '<div class="user-card-header"><span class="user-card-avatar placeholder"></span>'
	+ '<div class="user-card-identity placeholder-glow"><span class="placeholder col-8"></span><span class="placeholder placeholder-sm col-5"></span></div></div>'
	+ '</div>';

/**
 * One count of the card: the icon, the number and its label (like the counts of the forum and topic lists).
 */
function stat(icon: string, value: string | undefined, label: string | undefined): string {
	if (!value) {
		return '';
	}

	return `<span class="user-card-stat" title="${label ?? ''}"><i class="far fa-${icon}" aria-hidden="true"></i>`
		+ `<span class="user-card-stat-value">${value}</span>`
		+ (label ? `<span class="user-card-stat-label">${label}</span>` : '')
		+ '</span>';
}

/**
 * One line of the details (location, join date, interests, home page).
 */
function detail(icon: string, html: string | undefined): string {
	return html ? `<li><i class="fas fa-${icon}" aria-hidden="true"></i><span>${html}</span></li>` : '';
}

/**
 * The card: the avatar with the online status, the name, the real name and the rank, the counts, the trophies the user
 * shows, the details and the medals.
 */
function renderCard(info: UserCardInfo): string {
	const avatar = info.avatar
		? `<img src="${info.avatar.replace(/"/g, '&quot;')}" class="user-card-avatar" alt="" />`
		: '<span class="user-card-avatar"></span>';

	const status = info.statusText
		? `<span class="user-card-status ${info.online ? 'online' : 'offline'}" title="${info.statusText}"><span class="visually-hidden">${info.statusText}</span></span>`
		: '';

	const stats = stat('comment', info.posts, info.postsText)
		+ stat('thumbs-up', info.points, info.pointsText)
		+ (info.achievementPoints
			? `<span class="user-card-stat"><i class="fas fa-trophy" aria-hidden="true"></i><span class="user-card-stat-value">${info.achievementPoints}</span></span>`
			: '');

	const details = detail('map-marker-alt', info.location)
		+ detail('calendar-check', info.joined)
		+ detail('heart', info.interests)
		+ detail('globe', info.homePage ? `<a href="${info.homePage}" target="_blank" rel="nofollow noopener">${info.homePage}</a>` : undefined);

	return '<div class="user-card-popup">'
		+ '<div class="user-card-header">'
		+ `<div class="user-card-avatar-wrap">${avatar}${status}</div>`
		+ '<div class="user-card-identity">'
		+ (info.name ? `<div class="user-card-name">${info.name}</div>` : '')
		+ (info.realName ? `<div class="user-card-realname">${info.realName}</div>` : '')
		+ (info.rank ? `<span class="badge user-card-rank">${info.rank}</span>` : '')
		+ '</div></div>'
		+ (stats ? `<div class="user-card-stats">${stats}</div>` : '')
		+ (info.achievements ? `<div class="user-card-section user-card-achievements">${info.achievements}</div>` : '')
		+ (details ? `<ul class="user-card-details">${details}</ul>` : '')
		+ (info.medals ? `<div class="user-card-section user-card-medals">${info.medals}</div>` : '')
		+ '</div>';
}

function userCardContent(pop: HTMLElement, delay: number): void {
	const popover = new bootstrap.Popover(pop, {
		delay: {
			show: delay,
			hide: 100
		},
		trigger: 'hover',
		html: true,
		placement: 'auto',
		content: loadingContent,
		template: '<div class="popover popover-user" role="tooltip"><div class="popover-arrow"></div><div class="popover-body"></div></div>'
	});

	let loaded = false;

	pop.addEventListener('show.bs.popover', () => {
		if (loaded) {
			return;
		}

		loaded = true;

		fetch(pop.dataset.hovercard as string, {
			method: 'GET',
			headers: {
				RequestVerificationToken: (document.querySelector('input[name="__RequestVerificationToken"]') as HTMLInputElement).value,
				Accept: 'application/json',
				"Content-Type": 'application/json;charset=utf-8'
			}
		}).then(res => {
			if (!res.ok) {
				throw new Error(`user info ${res.status}`);
			}

			return res.json();
		}).then((info: UserCardInfo) => {
			popover.setContent({ '.popover-body': renderCard(info) });
		}).catch(error => {
			// the next hover tries again
			loaded = false;
			popover.hide();
			console.error(error);
		});
	});
}

_global.userCardContent = userCardContent;
