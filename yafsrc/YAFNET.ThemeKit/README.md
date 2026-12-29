# @yafnet/theme-kit

Create and build custom themes for [YetAnotherForum.NET](https://www.yetanotherforum.net/) without the forum source code.

The kit contains the SASS sources of all themes included in YAF.NET (the `yaf` theme and the [Bootswatch](https://bootswatch.com) themes), the forum styles the themes need, and a small command line tool to create and build themes.

> **Use the kit version of your forum version**: the kit 4.0.11 builds themes for YAF.NET 4.0.11. The themes contain styles for the forum markup and Bootstrap version of a release.

## Requirements

* [Node.js](https://nodejs.org/) 20 or newer
* Optional, for the email templates in the colors of your theme: the [.NET SDK](https://dotnet.microsoft.com/download) and the `bootstrap-email` tool:

  ```sh
  dotnet tool install --global BootstrapEmail.Net.Cli
  ```

  Without it the prebuilt email templates of the theme you started from are used.

## Quick start

```sh
mkdir my-forum-theme
cd my-forum-theme
npm init -y
npm install --save-dev @yafnet/theme-kit@4.0.11

npx yafnet-theme new mytheme --from cosmo
# change themes/mytheme/_variables.scss
npx yafnet-theme build
```

Zip the folder `dist/mytheme` and upload it in **Admin > Settings > Themes** of your forum (YAF.NET 4.2.4 or newer), or copy the folder to the `wwwroot/css/themes` folder. On the same page you can preview the theme and set it for the board.

## Commands

| Command | Description |
|---------|-------------|
| `yafnet-theme list` | Lists the themes of the kit you can start from. |
| `yafnet-theme new <name> [--from <theme>]` | Creates the theme `<name>` in the themes folder as a copy of a theme of the kit (default: `yaf`, plain Bootstrap). |
| `yafnet-theme build [<name>...]` | Builds all themes in the themes folder, or the named ones, into the output folder. |
| `yafnet-theme watch [<name>...]` | Builds the CSS again whenever a file in the themes folder changes. |

| Option | Description |
|--------|-------------|
| `--themes <folder>` | Folder of the theme sources (default: `themes`). |
| `--out <folder>` | Output folder (default: `dist`). Use the `wwwroot/css/themes` folder of a local forum to see the changes right away. |
| `--no-email` | `build`: only the CSS, not the email templates. |

## A theme

```
themes/mytheme/
├── _variables.scss               Bootstrap variables of the website: colors, fonts, spacing...
├── _bootswatch.scss              extra styles of a Bootswatch theme
├── bootstrap-forum.scss          main file: variables, Bootstrap, forum styles
├── _variables-email.scss         variables of the email templates (yaf theme only)
├── bootstrap-email.scss          main file of the email styles
├── bootstrap_email*.json         bootstrap-email configs (for the YAF.NET source build)
├── package.json                  name, version, description, author and website of the theme
├── preview-light.webp            optional: preview image in light mode, 800 x 500 (webp, png or jpg)
├── preview-dark.webp             optional: preview image in dark mode
└── yafnet-theme.json             the theme of the kit it was created from
```

The build creates:

```
dist/mytheme/
├── bootstrap-forum.min.css
├── bootstrap-forum.rtl.min.css  for right-to-left languages, created from the same source
├── EmailTemplate.html
├── DigestTopicTemplate.html
├── package.json                  if the theme has one
└── preview-light.webp, ...       if the theme has them
```

The first four files are needed by the forum (without `bootstrap-forum.rtl.min.css` the theme is shown in Arabic, Hebrew and Persian with the margins on the wrong side). Styles that must not be mirrored are marked with the comment `/* rtl:ignore */` (see [RTLCSS](https://rtlcss.com/learn/usage-guide/control-directives/)). The `package.json` and the preview images are shown in **Admin > Settings > Themes**:

```json
{
	"name": "mytheme",
	"version": "1.0.0",
	"description": "The colors of my website",
	"author": "Jane Doe",
	"homepage": "https://www.example.com/",
	"license": "MIT"
}
```

The `name` is the name of the theme folder in the forum: letters, digits, `-` and `_` only.

`bootstrap-forum.scss` imports Bootstrap and the forum styles from the kit:

```scss
@import "_variables.scss";
@import "bootstrap/scss/bootstrap";

@import "forum/chat.scss";
@import "choices/bs-theme.scss";
@import "netStack.scss";
```

Keep these imports. Your own CSS rules go at the end of the file.

All Bootstrap variables are listed in `node_modules/bootstrap/scss/_variables.scss` (dark mode: `_variables-dark.scss`).

## Update to a new YAF.NET version

Install the kit of the new version and build your theme again:

```sh
npm install --save-dev @yafnet/theme-kit@<new version>
npx yafnet-theme build
```

## More

See [Create a custom theme](https://github.com/YAFNET/YAFNET/wiki/Customization) in the YAF.NET wiki.

## License

Apache-2.0. The Bootswatch themes are licensed under the MIT license (see `LICENSE.md` in the theme folders).
