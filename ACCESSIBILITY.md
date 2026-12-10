# Accessibility

YAF.NET should be usable by everyone, also with a keyboard only, a screen reader, a magnifier or with high zoom. This page describes what we aim for, how it is checked, what the admins of a forum control themselves and how to report a barrier.

It covers YAF.NET 4.x (`master`). YAF.NET 3.x (`netfx`) only gets bug fixes, see the `ACCESSIBILITY.md` of that branch.

## Goal

We aim for the [Web Content Accessibility Guidelines (WCAG) 2.2](https://www.w3.org/TR/WCAG22/), level AA, for the pages of the forum and the admin pages, in the light and the dark mode.

YAF.NET does **not** claim to conform to WCAG. There has been no full manual audit and no systematic test with screen readers, and a forum shows content of its members and settings of its admins that the software can't check (see below). If your organization has to publish an accessibility statement, test your own forum with your own theme and settings.

## How it is checked

- **Automated audits**: the Lighthouse tests (`yafsrc/Tests/YAFNET.Tests.LighthouseTests`) audit the forum pages as guest and as member, and fail when the accessibility score of a page is below 90 of 100. Lighthouse uses [axe](https://github.com/dequelabs/axe-core).
- **Fixes**: accessibility bugs are fixed like other bugs and listed in [CHANGES.md](CHANGES.md), e.g. labels that were not linked to their fields, buttons without a name, wrong ARIA roles of the select lists.

Automated tests find only a part of the problems (missing names and labels, contrast, invalid ARIA). Whether a page makes sense when read aloud, whether the focus goes where it should after a dialog closes, or whether a feature can be used with the keyboard alone needs a person to check it. Reports about this are especially welcome.

## What the forum offers

- Pages in the language of the member, with the language set on the page (`lang`), also right-to-left languages.
- A light and a dark mode, which follow the setting of the operating system or the choice of the member.
- Two editors for posts: the WYSIWYG editor and a plain text editor with BB codes (Admin > Board Settings), the plain one is often easier to use with a screen reader.
- A link "Skip to main content" as the first stop of the Tab key on every page, and the content of the page is the main landmark.
- Images in posts: the description of `[img=https://example.com/photo.jpg]A red bicycle[/img]` is the alternative text of the image, an image without one is read as "Posted image".
- Relative times ("5 minutes ago") have the full date and time in their tooltip.

## Known limitations

- **Charts** of the admin dashboard (registrations, posts, browsers, platforms, countries) are drawn on a `canvas` and have no text alternative yet; screen readers can't read them.
- **Content from other sites** (videos and other media of the media BB code, link previews, images from other sites) is as accessible as the site it comes from.

## What the admins of a forum control

Some things that decide how accessible a forum is are settings of the forum, not of the software:

- **Colors of roles and ranks** (the style of a group or rank, e.g. a red name for administrators): choose colors with enough contrast (4.5:1) against the background, in the light **and** the dark mode. A pure red (`#ff0000`) on white is below that.
- **Themes and custom CSS**: a changed theme needs its own check of the contrast and the focus outlines.
- **Announcements, custom BB codes, custom profile fields and pages of plugins**: they are HTML written by the admin or a developer; give images an alternative text, fields a label and keep headings in order.
- **Posts of the members**: a member who posts only an image without a description, or text as an image, makes the post inaccessible.

## Reporting a barrier

Please open an [accessibility issue](https://github.com/YAFNET/YAFNET/issues/new?template=accessibility.yml) and tell us:

- the page or the feature (a link, if the forum is public),
- what you tried to do and what stopped you,
- the browser, the operating system and the assistive technology you use (e.g. NVDA 2025.3 with Firefox, VoiceOver on iOS 26, zoom 200 %),
- the YAF.NET version (in the footer of the forum).

If you can't use GitHub, write to [support@yetanotherforum.net](mailto:support@yetanotherforum.net). Pull requests that fix a barrier are welcome too, see [CONTRIBUTING.md](CONTRIBUTING.md).
