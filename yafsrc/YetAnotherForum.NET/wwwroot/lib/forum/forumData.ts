/**
 * Gets a setting or text the layout has for the scripts (a data attribute of the element around the forum, e.g.
 * liveUpdates for data-live-updates). In a site with its own copy of the forum layout of an older version it is
 * still on the body.
 */
export function forumData(name: string): string | undefined {
	return document.querySelector<HTMLElement>('.yafnet')?.dataset[name] ?? document.body?.dataset[name];
}
