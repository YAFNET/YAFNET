# Accessibility

YAF.NET should be usable by everyone, also with a keyboard only, a screen reader, a magnifier or with high zoom. This page describes the state of YAF.NET 3.x (`netfx`), what the admins of a forum control themselves and how to report a barrier.

YAF.NET 3.x only gets bug fixes. The accessibility work (automated audits, the goal WCAG 2.2 AA) happens in YAF.NET 4.x, see the [ACCESSIBILITY.md of `master`](https://github.com/YAFNET/YAFNET/blob/master/ACCESSIBILITY.md). If accessibility matters for your forum, we recommend YAF.NET 4.x.

## State of 3.x

YAF.NET 3.x does **not** claim to conform to the [Web Content Accessibility Guidelines (WCAG)](https://www.w3.org/TR/WCAG22/). Its pages have no automated accessibility tests and there has been no audit. Barriers that are reported are fixed like other bugs where this is possible without a redesign, and listed in [CHANGES.md](CHANGES.md).

What the forum offers:

- Pages in the language of the member, with the language set on the page (`lang`), also right-to-left languages (`dir="rtl"`).
- A light and a dark mode, which follow the setting of the operating system or the choice of the member.
- Two editors for posts: a plain text editor with BB codes (the default) and the WYSIWYG editor (Admin > Board Settings); the plain one is often easier to use with a screen reader.
- Images in posts: the description of `[img=https://example.com/photo.jpg]A red bicycle[/img]` is the alternative text of the image, an image without one is read as "Posted image".
- Relative times ("5 minutes ago") have the full date and time in their tooltip.

## Known limitations

- **Content from other sites** (videos and other media of the media BB code, images from other sites) is as accessible as the site it comes from.

## What the admins of a forum control

Some things that decide how accessible a forum is are settings of the forum, not of the software:

- **Colors of roles and ranks** (the style of a group or rank, e.g. a red name for administrators): choose colors with enough contrast (4.5:1) against the background, in the light **and** the dark mode. A pure red (`#ff0000`) on white is below that.
- **Themes and custom CSS**: a changed theme needs its own check of the contrast and the focus outlines.
- **Announcements, custom BB codes and custom profile fields**: they are HTML written by the admin; give images an alternative text, fields a label and keep headings in order.
- **Posts of the members**: a member who posts only an image without a description, or text as an image, makes the post inaccessible.

## Reporting a barrier

Please open an [accessibility issue](https://github.com/YAFNET/YAFNET/issues/new?template=accessibility.yml), choose "YAF.NET 3.x" as the edition and tell us:

- the page or the feature (a link, if the forum is public),
- what you tried to do and what stopped you,
- the browser, the operating system and the assistive technology you use (e.g. NVDA 2025.3 with Firefox, VoiceOver on iOS 26, zoom 200 %),
- the YAF.NET version (in the footer of the forum).

If you can't use GitHub, write to [support@yetanotherforum.net](mailto:support@yetanotherforum.net). Pull requests that fix a barrier are welcome too, see [CONTRIBUTING.md](CONTRIBUTING.md).
