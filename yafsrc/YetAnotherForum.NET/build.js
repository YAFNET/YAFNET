/**
 * Build process for YetAnotherForum.NET
 *
 * Usage: node build.js [task], or npm run [task] (see the scripts in package.json)
 * Without a task the js and css files are built.
 * node build.js --if-changed (run by the build of the YAF-*.csproj projects) skips webpack and the css files when their sources didn't change.
 */

const { execFileSync, execSync } = require('node:child_process');
const fs = require('node:fs');
const path = require('node:path');
const { fileURLToPath } = require('node:url');

const autoprefixer = require('autoprefixer');
const CleanCSS = require('clean-css');
const postcss = require('postcss');
const rtlcss = require('rtlcss');
const sass = require('sass');
const webp = require('webp-converter');

const generateFontAwesomeIcons = require('./fontawesome-icons.js');
const pkg = require('./package.json');

process.chdir(__dirname);

const themesFolder = 'wwwroot/lib/themes';

/**
 * The npm package @yafnet/theme-kit, the theme sources and forum styles to build a theme without the source code.
 */
const themeKitFolder = '../YAFNET.ThemeKit';

/**
 * The chat package YAFNET.UI.Chat, it has its own package.json and scripts.
 */
const chatFolder = '../YAFNET.UI/YAFNET.UI.Chat';

const themes = fs.readdirSync(themesFolder, { withFileTypes: true })
	.filter(entry => entry.isDirectory())
	.map(entry => entry.name);

/**
 * The css files as [source, destination].
 */
const stylesheets = [
	['wwwroot/lib/flag-icons/flag-icons.scss', 'wwwroot/css/flag-icons.min.css'],
	['wwwroot/lib/InstallWizard.scss', 'wwwroot/css/InstallWizard.min.css'],
	['wwwroot/lib/forum.scss', 'wwwroot/css/forum.min.css'],
	['wwwroot/lib/forum-admin.scss', 'wwwroot/css/forum-admin.min.css'],
	...themes.map(theme => [`${themesFolder}/${theme}/bootstrap-forum.scss`, `wwwroot/css/themes/${theme}/bootstrap-forum.min.css`])
];

/**
 * The style sheet for right-to-left languages of a style sheet (forum.min.css -> forum.rtl.min.css), the link tags load
 * it for these languages (StyleSheetTagHelper).
 */
const rtlFile = destination => destination.replace(/\.min\.css$/, '.rtl.min.css');

/**
 * The flags have no left or right side, the link tags load the normal file when there is no other one.
 */
const hasRtlFile = destination => !destination.endsWith('/flag-icons.min.css');

/**
 * The styles of the editor, copied from its package by updateSCEditor.
 */
const editorStylesheet = 'wwwroot/css/sceditor.min.css';

/**
 * The package.json of the themes (name, version, author and website, shown in Admin > Themes) as [source, destination].
 */
const themePackages = themes
	.map(theme => [`${themesFolder}/${theme}/package.json`, `wwwroot/css/themes/${theme}/package.json`])
	.filter(([source]) => fs.existsSync(source));

/**
 * The npm package with the Bootswatch themes.
 */
const bootswatchPackage = '@w8tcha/bootswatch';

const installedVersion = name => JSON.parse(fs.readFileSync(`node_modules/${name}/package.json`, 'utf8')).version;

const themeVersion = /"version": "([^"]*)"/;

/**
 * Writes the version into the package.json of a theme.
 */
function setThemeVersion(theme, version) {
	const file = `${themesFolder}/${theme}/package.json`;
	const content = fs.readFileSync(file, 'utf8');
	const current = themeVersion.exec(content)?.[1];

	if (current !== version) {
		fs.writeFileSync(file, content.replace(themeVersion, `"version": "${version}"`));
		console.log(`theme ${theme}: ${current} -> ${version}`);
	}
}

/**
 * Copies the package.json of the themes to the built themes.
 */
function copyThemePackages() {
	for (const [source, destination] of themePackages) {
		fs.copyFileSync(source, destination);
	}
}

/**
 * The theme bootstrap is built from the installed Bootstrap, so it always has its version. The Bootswatch themes are
 * copies, they are only changed by updateBootswatchThemes.
 */
function checkThemeVersions() {
	setThemeVersion('bootstrap', installedVersion('bootstrap'));

	const bootswatch = installedVersion(bootswatchPackage);
	const current = themeVersion.exec(fs.readFileSync(`${themesFolder}/cosmo/package.json`, 'utf8'))?.[1];

	if (current !== bootswatch) {
		console.warn(`The Bootswatch themes have the version ${current}, installed is ${bootswatch}: run "npm run updateBootswatchThemes"`);
	}
}

/**
 * The themes import Bootstrap ("bootstrap/scss/bootstrap") and the forum styles ("forum/chat.scss", ...) from the load paths,
 * not with relative paths, so a theme folder can be compiled outside of the source too (see the theme kit).
 */
const sassOptions = {
	silenceDeprecations: ['color-functions', 'global-builtin', 'import', 'legacy-js-api', 'if-function'],
	loadPaths: ['node_modules', 'wwwroot/lib']
};

/**
 * The nuspec files of the packages which depend on other YAF.NET packages.
 */
const nuspecsWithDependencies = [
	'../YAFNET.Configuration/YAFNET.Configuration.nuspec',
	'../YAFNET.Core/YAFNET.Core.nuspec',
	'../YAFNET.Data/YAFNET.Data.MySql/YAFNET.Data.MySql.nuspec',
	'../YAFNET.Data/YAFNET.Data.PostgreSQL/YAFNET.Data.PostgreSQL.nuspec',
	'../YAFNET.Data/YAFNET.Data.Sqlite/YAFNET.Data.Sqlite.nuspec',
	'../YAFNET.Data/YAFNET.Data.Sqlite.Data/YAFNET.Data.Sqlite.Data.nuspec',
	'../YAFNET.Data/YAFNET.Data.SqlServer/YAFNET.Data.SqlServer.nuspec'
];

/**
 * The project of the sample application, in the repository YAF.SampleApp next to the YAF.NET repository.
 */
const sampleAppProject = '../../../YAF.SampleApp/YAF.SampleApp/YAF.SampleApp.csproj';

/**
 * The Umbraco package YAFNET.Umbraco.Forums, in the repository YAF.Umbraco.Plugins.Forums next to the YAF.NET repository.
 */
const umbracoFolder = '../../../YAF.Umbraco.Plugins.Forums';

/**
 * The patterns have no g flag on purpose: only the first match of each pattern is a YAF.NET version,
 * e.g. the first dependency with exclude in a nuspec is a YAF.NET package, the others are third party packages.
 */
const versionReplacements = [
	{
		files: [
			'../Directory.Build.props',
			'../Tests/Directory.Build.props',
			'../YAFNET.UI/YAFNET.RazorPages/YAFNET.RazorPages.csproj',
			`${chatFolder}/YAFNET.UI.Chat.csproj`
		],
		patterns: [
			[/Version>([\d.]+)<\//, `Version>${pkg.version}</`],
			[/AssemblyVersion>([\d.]+)<\//, `AssemblyVersion>${pkg.version}</`],
			[/FileVersion>([\d.]+)<\//, `FileVersion>${pkg.version}</`]
		]
	},
	{
		files: [
			...nuspecsWithDependencies,
			'../YAFNET.Types/YAFNET.Types.nuspec',
			'../YAFNET.Web/YAFNET.Web.nuspec'
		],
		patterns: [
			[/version>([\d.]+)<\//, `version>${pkg.version}</`]
		]
	},
	{
		files: [
			`${themeKitFolder}/package.json`,
			`${chatFolder}/package.json`,
			`${themesFolder}/yaf/package.json`
		],
		patterns: [
			[/"version": "([\d.]+)"/, `"version": "${pkg.version}"`]
		]
	},
	{
		// the lock file has the version twice, both after the name of the package (g flag)
		files: [`${chatFolder}/package-lock.json`],
		patterns: [
			[/"name": "yafnet-chat",(\s+)"version": "([\d.]+)"/g, `"name": "yafnet-chat",$1"version": "${pkg.version}"`]
		]
	},
	{
		files: nuspecsWithDependencies,
		patterns: [
			[/version="([\d.]+)" exclude/, `version="${pkg.version}" exclude`],
			[/id="YAFNET.Configuration" version="([\d.]+)"/, `id="YAFNET.Configuration" version="${pkg.version}"`],
			[/id="YAFNET.Core" version="([\d.]+)"/, `id="YAFNET.Core" version="${pkg.version}"`],
			[/id="YAFNET.Types" version="([\d.]+)"/, `id="YAFNET.Types" version="${pkg.version}"`]
		]
	},
	{
		// the sample application (repository YAF.SampleApp next to this one) builds against the YAF.NET packages:
		// its version and all YAFNET package references (g flag, they are all YAF.NET packages)
		files: [sampleAppProject],
		optional: true,
		patterns: [
			[/Version>([\d.]+)<\//, `Version>${pkg.version}</`],
			[/Include="(YAFNET\.[\w.]+)" Version="([\d.]+)"/g, `Include="$1" Version="${pkg.version}"`]
		]
	},
	{
		// the Umbraco package has the version of YAF.NET: its own version, the YAFNET packages it builds against and the readme files
		files: [
			`${umbracoFolder}/Directory.Build.props`,
			`${umbracoFolder}/Directory.Packages.props`,
			`${umbracoFolder}/README.md`,
			`${umbracoFolder}/umbraco-marketplace-readme.md`
		],
		optional: true,
		patterns: [
			[/<Version>([\d.]+)<\//, `<Version>${pkg.version}</`],
			[/<YafVersion>([\d.]+)<\//, `<YafVersion>${pkg.version}</`],
			[/\[YAF\.NET ([\d.]+)\]/, `[YAF.NET ${pkg.version}]`],
			[/badge\/YAF\.NET-([\d.]+)-/, `badge/YAF.NET-${pkg.version}-`],
			[/\| YAF\.NET \| ([\d.]+)/, `| YAF.NET | ${pkg.version}`],
			[/Workarounds for YAF ([\d.]+)/, `Workarounds for YAF ${pkg.version}`]
		]
	}
];

/**
 * Copies the files of a folder (and its sub folders) which match the filter.
 */
function copyFiles(from, to, filter) {
	let count = 0;

	for (const entry of fs.readdirSync(from, { withFileTypes: true, recursive: true })) {
		if (entry.isFile() && filter(entry.name)) {
			const source = path.join(entry.parentPath, entry.name);
			const destination = path.join(to, path.relative(from, source));

			fs.mkdirSync(path.dirname(destination), { recursive: true });
			fs.copyFileSync(source, destination);
			count++;
		}
	}

	console.log(`${from} -> ${to} (${count} files)`);
}

const hasExtension = (...extensions) => name => extensions.includes(path.extname(name));

/**
 * The rules a style sheet has for right-to-left pages ([dir="rtl"], e.g. of Choices and the lightbox) are not mirrored,
 * they would be on the wrong side again.
 */
const keepRtlRules = {
	postcssPlugin: 'keep-rtl-rules',
	Once(root) {
		// the script of the editor sets the classes of the toolbar for the left and the right edge of the screen
		root.walkRules(/\[dir=["']?rtl|\.sceditor-toolbar-more-/, rule => {
			rule.before({ text: 'rtl:ignore' });
		});
	}
};

/**
 * Minifies the css and writes the file.
 */
function writeStylesheet(destination, css) {
	fs.writeFileSync(destination, css);

	const minified = new CleanCSS().minify([destination]);

	if (minified.errors.length > 0) {
		throw new Error(`${destination}: ${minified.errors.join(', ')}`);
	}

	// the themes import their web fonts from Google Fonts, these imports are kept on purpose
	for (const warning of minified.warnings.filter(w => !w.startsWith('Skipping remote @import'))) {
		console.warn(`${destination}: ${warning}`);
	}

	fs.writeFileSync(destination, minified.styles);
}

/**
 * Mirrors a style sheet for right-to-left languages (with RTLCSS like Bootstrap; "rtl:ignore" comments in the scss
 * files mark the rules that are not mirrored).
 */
async function writeRtlStylesheet(destination, css) {
	const mirrored = await postcss([keepRtlRules, rtlcss]).process(css, { from: destination, to: destination, map: false });

	writeStylesheet(rtlFile(destination), mirrored.css);
}

/**
 * Compiles a scss file, adds the vendor prefixes and minifies the result, also mirrored for right-to-left languages.
 */
async function buildStylesheet([source, destination], prefixer) {
	// compile (sync) is ~5 times faster than compileAsync, the async version doesn't run in parallel anyway
	const compiled = sass.compile(source, sassOptions);
	const prefixed = await prefixer.process(compiled.css, { from: destination, to: destination, map: false });

	for (const warning of prefixed.warnings()) {
		console.warn(`${destination}: ${warning}`);
	}

	fs.mkdirSync(path.dirname(destination), { recursive: true });
	writeStylesheet(destination, prefixed.css);

	if (hasRtlFile(destination)) {
		await writeRtlStylesheet(destination, prefixed.css);
	}
}

function runWebpack() {
	execFileSync(process.execPath, [require.resolve('webpack-cli/bin/cli.js')], { stdio: 'inherit' });
}

// the chat has its own webpack config and node_modules (npm install in its folder)
function runChatWebpack() {
	execFileSync(process.execPath, ['node_modules/webpack-cli/bin/cli.js'], { cwd: chatFolder, stdio: 'inherit' });
}

// writes the Font Awesome icons used by the forum to wwwroot/lib/_fontawesome-icons.scss
// (after webpack, the built scripts are scanned too)
function findFontAwesomeIcons() {
	generateFontAwesomeIcons(console.log);
}

async function buildStylesheets() {
	const prefixer = postcss([autoprefixer({ overrideBrowserslist: 'defaults' })]);

	checkThemeVersions();

	await Promise.all(stylesheets.map(stylesheet => buildStylesheet(stylesheet, prefixer)));

	// the styles of the editor are built in its package
	await writeRtlStylesheet(editorStylesheet, fs.readFileSync(editorStylesheet, 'utf8'));

	copyThemePackages();

	console.log(`${stylesheets.length} css files created, also for right-to-left languages`);
}

/**
 * The images which are converted to webp, the webp file is written next to the source image.
 */
const webpImages = 'wwwroot/**/*.{png,jpg,gif}';

const webpQuality = 80;

/**
 * Converts the images to webp, gif files with gif2webp so animations are kept.
 */
async function convertToWebp() {
	webp.grant_permission();

	const images = fs.globSync(webpImages, { exclude: name => name === 'node_modules' });

	if (images.length === 0) {
		console.log(`no images found for ${webpImages}`);
		return;
	}

	const results = await Promise.allSettled(images.map(async image => {
		const destination = path.join(path.dirname(image), `${path.parse(image).name}.webp`);
		const convert = path.extname(image).toLowerCase() === '.gif' ? webp.gwebp : webp.cwebp;

		await convert(image, destination, `-q ${webpQuality}`);

		console.log(`${image} -> ${destination}`);
	}));

	const failed = results.filter(result => result.status === 'rejected');

	for (const { reason } of failed) {
		console.error(reason.message);
	}

	if (failed.length > 0) {
		throw new Error(`${failed.length} of ${images.length} images could not be converted`);
	}

	console.log(`${images.length} images converted`);
}

function buildEmailTemplates(template, config) {
	for (const theme of themes) {
		console.log(`Build ${theme} theme ${template}`);

		execSync(
			`bootstrap-email -f wwwroot/resources/${template} -d wwwroot/css/themes/${theme}/${template} -c ${themesFolder}/${theme}/${config}`,
			{ stdio: 'inherit' });
	}

	fs.rmSync('.sass-cache', { recursive: true, force: true });
}

/**
 * The files of the forum (outside the theme folders) which the themes import, found by compiling every theme.
 */
async function themeImports() {
	const lib = path.resolve('wwwroot/lib') + path.sep;
	const themesRoot = path.resolve(themesFolder) + path.sep;
	const files = new Set();

	for (const theme of themes) {
		const compiled = sass.compile(`${themesFolder}/${theme}/bootstrap-forum.scss`, sassOptions);

		compiled.loadedUrls
			.map(url => fileURLToPath(url))
			.filter(file => file.startsWith(lib) && !file.startsWith(themesRoot))
			.forEach(file => files.add(path.relative(lib, file)));
	}

	return [...files].sort();
}

/**
 * Creates the content of the theme kit package: the theme sources, the forum styles they import, the email sass files
 * and templates, and the prebuilt email templates (used when bootstrap-email isn't installed).
 */
async function buildThemeKit() {
	for (const folder of ['email', 'scss', 'themes']) {
		fs.rmSync(path.join(themeKitFolder, folder), { recursive: true, force: true });
	}

	for (const file of await themeImports()) {
		const destination = path.join(themeKitFolder, 'scss', file);

		fs.mkdirSync(path.dirname(destination), { recursive: true });
		fs.copyFileSync(path.join('wwwroot/lib', file), destination);
		console.log(`scss/${file.replaceAll('\\', '/')}`);
	}

	fs.cpSync(themesFolder, path.join(themeKitFolder, 'themes'), { recursive: true });
	fs.cpSync('wwwroot/lib/bootstrap-email', path.join(themeKitFolder, 'email/bootstrap-email'), { recursive: true });

	fs.mkdirSync(path.join(themeKitFolder, 'email/resources'), { recursive: true });

	for (const template of ['EmailTemplate.html', 'DigestTopicTemplate.html']) {
		fs.copyFileSync(`wwwroot/resources/${template}`, path.join(themeKitFolder, 'email/resources', template));

		for (const theme of themes) {
			const destination = path.join(themeKitFolder, 'email/prebuilt', theme, template);

			fs.mkdirSync(path.dirname(destination), { recursive: true });
			fs.copyFileSync(`wwwroot/css/themes/${theme}/${template}`, destination);
		}
	}

	fs.copyFileSync('../../LICENSE.md', path.join(themeKitFolder, 'LICENSE.md'));
	fs.copyFileSync('../../NOTICE', path.join(themeKitFolder, 'NOTICE'));

	// the kit has the version of the forum, and the Bootstrap and build tool versions the forum is built with
	const kitPackageFile = path.join(themeKitFolder, 'package.json');
	const kitPackage = JSON.parse(fs.readFileSync(kitPackageFile, 'utf8'));
	const bootstrap = installedVersion('bootstrap');

	kitPackage.version = pkg.version;
	kitPackage.dependencies.bootstrap = bootstrap;

	for (const dependency of ['autoprefixer', 'clean-css', 'postcss', 'rtlcss', 'sass']) {
		// "npm:sass@^1.0.0" is the version of an alias
		kitPackage.dependencies[dependency] = pkg.devDependencies[dependency].replace(/^npm:.+@/, '');
	}

	fs.writeFileSync(kitPackageFile, `${JSON.stringify(kitPackage, null, '\t')}\n`);

	console.log(`theme kit ${kitPackage.version} with ${themes.length} themes and Bootstrap ${bootstrap} created in ${themeKitFolder}`);
}

/**
 * With --if-changed (used by the build of the YAF-*.csproj projects) a step is skipped when none of its sources
 * changed since it last ran and all its files exist. A stamp file records when a step ran (webpack doesn't
 * rewrite unchanged scripts, so the dates of the built files can't be used). npm install changes
 * node_modules/.package-lock.json and removes the stamps (they are in node_modules/.cache).
 */
const ifChanged = process.argv.includes('--if-changed');

const stampFolder = 'node_modules/.cache/yafnet-build';

const packageFiles = ['package.json', 'node_modules/.package-lock.json'];

const steps = {
	webpack: {
		files: [...packageFiles, 'webpack.config.js', 'tsconfig.json'],
		patterns: ['wwwroot/lib/**/*.{ts,js,css}'],
		outputs: () => require('./webpack.config.js').flatMap(config => Object.keys(config.entry)
			.map(name => path.join(config.output.path, config.output.filename.replace('[name]', name))))
	},
	css: {
		// _fontawesome-icons.scss is only written when the used icons changed
		files: [...packageFiles, 'build.js'],
		patterns: ['wwwroot/lib/**/*.scss', `${themesFolder}/*/package.json`],
		outputs: () => [...stylesheets.flatMap(([, destination]) => hasRtlFile(destination) ? [destination, rtlFile(destination)] : [destination]), rtlFile(editorStylesheet), ...themePackages.map(([, destination]) => destination)]
	}
};

function newestModified({ files, patterns }) {
	return Math.max(...[...files.filter(file => fs.existsSync(file)), ...fs.globSync(patterns)]
		.map(file => fs.statSync(file).mtimeMs));
}

/**
 * Runs the step unless --if-changed is set and its files are up to date.
 */
async function runStep(name, action) {
	const step = steps[name];
	const stamp = path.join(stampFolder, `${name}.stamp`);

	if (ifChanged
		&& fs.existsSync(stamp)
		&& step.outputs().every(file => fs.existsSync(file))
		&& newestModified(step) <= fs.statSync(stamp).mtimeMs) {
		console.log(`${name} skipped, nothing changed (npm run build builds everything)`);
		return;
	}

	// the time before the step, so files changed while it runs are built next time
	const started = new Date();

	await action();

	fs.mkdirSync(stampFolder, { recursive: true });
	fs.writeFileSync(stamp, '');
	fs.utimesSync(stamp, started, started);
}

const tasks = {
	async default() {
		await runStep('webpack', runWebpack);
		findFontAwesomeIcons();
		await runStep('css', buildStylesheets);
	},

	async css() {
		findFontAwesomeIcons();
		await buildStylesheets();
	},

	webpack: runWebpack,

	fontAwesomeIcons: findFontAwesomeIcons,

	webp: convertToWebp,

	updateFontAwesome() {
		copyFiles('node_modules/@fortawesome/fontawesome-free/webfonts', 'wwwroot/webfonts', name => name.includes('.'));
	},

	async updateBootswatchThemes() {
		const dist = `node_modules/${bootswatchPackage}/dist`;
		const version = installedVersion(bootswatchPackage);

		for (const theme of fs.readdirSync(dist)) {
			if (!themes.includes(theme)) {
				console.warn(`${theme} is new in Bootswatch ${version}, it is not copied: create the folder ${themesFolder}/${theme} like the ones of the other themes`);
				continue;
			}

			copyFiles(`${dist}/${theme}`, `${themesFolder}/${theme}`, hasExtension('.scss'));

			// the themes have the version of Bootswatch
			setThemeVersion(theme, version);
		}

		await buildStylesheets();
	},

	updateFlagIcons() {
		copyFiles('node_modules/flag-icons/sass', 'wwwroot/lib/flag-icons', hasExtension('.scss'));
		copyFiles('node_modules/flag-icons/flags', 'wwwroot/css/flags', hasExtension('.svg'));

		const variables = 'wwwroot/lib/flag-icons/_variables.scss';

		fs.writeFileSync(variables, fs.readFileSync(variables, 'utf8').replaceAll('../flags', 'flags'));
	},

	async updateSCEditor() {
		const dist = 'node_modules/@yafnet/sceditor/dist';

		// the styles of the editor (the content styles of the editor are in forum.min.css)
		copyFiles(dist, 'wwwroot/css', name => name === 'sceditor.min.css');
		await writeRtlStylesheet(editorStylesheet, fs.readFileSync(editorStylesheet, 'utf8'));
		copyFiles(`${dist}/languages`, 'wwwroot/js/sceditor/languages', hasExtension('.js'));
		copyFiles(dist, 'wwwroot/js/sceditor', name => name === 'sceditor.min.js');
	},

	emailTemplates() {
		buildEmailTemplates('EmailTemplate.html', 'bootstrap_email.json');
		buildEmailTemplates('DigestTopicTemplate.html', 'bootstrap_email-digest.json');
	},

	themeKit: buildThemeKit,

	publishDocker() {
		for (const database of ['sqlserver', 'mysql', 'postgresql', 'sqlite']) {
			const image = `yafnet/yafnet:latest-${database}`;

			execSync(`docker build -t ${image} -f docker/yaf-${database}/Dockerfile .`, { cwd: '..', stdio: 'inherit' });
			execSync(`docker push ${image}`, { cwd: '..', stdio: 'inherit' });
		}
	},

	async updateVersionNumber() {
		for (const { files, patterns, optional } of versionReplacements) {
			for (const file of files) {
				if (optional && !fs.existsSync(file)) {
					console.log(`${file} not found, skipped`);
					continue;
				}

				const content = fs.readFileSync(file, 'utf8');

				fs.writeFileSync(file, patterns.reduce((text, [match, replacement]) => text.replace(match, replacement), content));
			}
		}

		// the version of the theme yaf
		copyThemePackages();

		console.log(`version set to ${pkg.version}`);

		// the header of the built scripts contains the version
		await runStep('webpack', runWebpack);
		runChatWebpack();
	}
};

async function main() {
	const name = process.argv.slice(2).find(arg => !arg.startsWith('--')) ?? 'default';

	if (!Object.hasOwn(tasks, name)) {
		throw new Error(`Unknown task "${name}", available tasks: ${Object.keys(tasks).join(', ')}`);
	}

	const start = performance.now();

	await tasks[name]();

	console.log(`${name} finished in ${((performance.now() - start) / 1000).toFixed(1)}s`);
}

main().catch(error => {
	console.error(error.formatted ?? error.message ?? error);
	process.exitCode = 1;
});
