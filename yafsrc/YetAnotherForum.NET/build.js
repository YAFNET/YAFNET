/**
 * Build process for YetAnotherForum.NET
 *
 * Usage: node build.js [task], or npm run [task] (see the scripts in package.json)
 * Without a task the js and css files are built.
 */

const { execSync } = require('node:child_process');
const fs = require('node:fs');
const path = require('node:path');

const autoprefixer = require('autoprefixer');
const CleanCSS = require('clean-css');
const postcss = require('postcss');
const sass = require('sass');
const UglifyJS = require('uglify-js');

const pkg = require('./package.json');

process.chdir(__dirname);

const themesFolder = 'Content/Themes';

/**
 * The themes of the forum. A folder without bootstrap-forum.scss is no theme (Bootswatch has more themes than the forum).
 */
const themes = fs.readdirSync(themesFolder, { withFileTypes: true })
	.filter(entry => entry.isDirectory() && fs.existsSync(`${themesFolder}/${entry.name}/bootstrap-forum.scss`))
	.map(entry => entry.name);

/**
 * The css files (without extension), the scss file is compiled to a css file and a minified css file next to it.
 */
const stylesheets = [
	'Content/InstallWizard',
	'Content/forum',
	'Content/forum-admin',
	...themes.map(theme => `${themesFolder}/${theme}/bootstrap-forum`)
];

const sassOptions = {
	silenceDeprecations: ['color-functions', 'global-builtin', 'import', 'legacy-js-api', 'if-function']
};

const bootstrapScript = 'node_modules/bootstrap/dist/js/bootstrap.bundle.js';
const bootboxScript = 'node_modules/@w8tcha/bootbox/dist/bootbox.iife.js';
const darkEditableScript = 'node_modules/@w8tcha/dark-editable/dist/dark-editable.iife.js';
const notifyScript = 'node_modules/@w8tcha/bootstrap-notify/dist/bootstrap-notify.iife.js';

/**
 * The scripts of all pages, after Bootstrap and the dialogs.
 */
const commonScripts = [
	'Scripts/forum/bootstrap-touchspin.js',
	'Scripts/choices/assets/scripts/choices.js',
	'node_modules/@w8tcha/bs5-lightbox/dist/bs5-lightbox.iife.js',
	'Scripts/forum/yaf.hoverCard.js',
	'Scripts/prism.js',
	'node_modules/long-press-event/src/long-press-event.js',
	'Scripts/forum/yaf.Utilities.js',
	'Scripts/forum/yaf.Album.js'
];

const forumScripts = [
	...commonScripts,
	'Scripts/forum/yaf.Attachments.js',
	'Scripts/forum/yaf.Notify.js',
	'Scripts/forum/yaf.SearchResults.js',
	'Scripts/forum/yaf.SimilarTitles.js',
	'Scripts/forum/yaf.Paging.js',
	'Scripts/forum/yaf.Main.js',
	'Scripts/forum/yaf.contextMenu.js'
];

const adminScripts = [
	...commonScripts,
	'Scripts/forum/yaf.Notify.js',
	'Scripts/forum/yaf.Paging.js',
	'Scripts/forum/yaf.Main.js',
	'Scripts/forum/yaf.contextMenu.js'
];

/**
 * The script bundles: the sources are combined in the file "combined" (readable, optional) and minified in the file "minified".
 * The DNN module has its own bundles without Bootstrap, DNN loads it.
 */
const bundles = [
	{
		sources: ['Scripts/forum/color-modes.js'],
		minified: 'Scripts/themeSelector.min.js'
	},
	{
		sources: [bootstrapScript, 'Scripts/forum/InstallWizard.js'],
		combined: 'Scripts/InstallWizard.comb.js',
		minified: 'Scripts/InstallWizard.comb.min.js'
	},
	{
		sources: ['Scripts/editor/editor.js', 'Scripts/editor/autoCloseTags.js', 'Scripts/editor/mentions.js'],
		combined: 'Scripts/editor/editor.comb.js',
		minified: 'Scripts/editor/editor.min.js'
	},
	{
		sources: [bootstrapScript, bootboxScript, darkEditableScript, notifyScript, ...forumScripts],
		combined: 'Scripts/forumExtensions.js',
		minified: 'Scripts/forumExtensions.min.js'
	},
	{
		sources: [bootboxScript, darkEditableScript, notifyScript, ...forumScripts],
		combined: 'Scripts/forumExtensionsDnn.js',
		minified: 'Scripts/forumExtensionsDnn.min.js'
	},
	{
		sources: [bootstrapScript, bootboxScript, darkEditableScript, notifyScript, ...adminScripts],
		combined: 'Scripts/forumAdminExtensions.js',
		minified: 'Scripts/forumAdminExtensions.min.js'
	},
	{
		sources: [bootboxScript, notifyScript, darkEditableScript, ...adminScripts],
		combined: 'Scripts/forumAdminExtensionsDnn.js',
		minified: 'Scripts/forumAdminExtensionsDnn.min.js'
	}
];

/**
 * The rules for the controls of ASP.NET, which can't have the classes of Bootstrap. They are added to the copy of Bootstrap.
 */
const bootstrapExtensions = `

.form-check-custom input {
    @extend .form-check-input;
}

.form-check-custom label {
    @extend .form-check-label
}

.aspNetDisabled input {
    @extend .form-check-input;
}

.aspNetDisabled label {
    @extend .form-check-label
}

.form-check-inline li {
    @extend .form-check-inline;
    margin-right: 2rem;
}`;

/**
 * The manifest of the DNN module, in the repository YAFNET-DNN.
 */
const dnnManifest = '../../../../../../Documents/GitHub/YAFNET-DNN/yaf_dnn/Installation/YAF.DotNetNuke.Module.dnn';

const sampleAppFolder = '../../../YAF.SampleWebApplication/YAF.SampleWebApplication';

const mojoPortalFolder = '../../../YAFNET-mojoPortal';

/**
 * The files with the version of YAF.NET. The files of the other repositories (next to this one) are skipped when they don't exist.
 */
const versionReplacements = [
	{
		file: '../GlobalAssemblyInfo.cs',
		patterns: [
			[/(AssemblyInformationalVersion\(")[\d.]+("\))/, pkg.version],
			[/(AssemblyVersion\(")[\d.]+("\))/, `${pkg.version}.0`],
			[/(AssemblyFileVersion\(")[\d.]+("\))/, `${pkg.version}.0`]
		]
	},
	{
		file: `${sampleAppFolder}/package.json`,
		optional: true,
		patterns: [[/("version":\s*")[\d.]+(")/, pkg.version]]
	},
	{
		file: `${sampleAppFolder}/Properties/AssemblyInfo.cs`,
		optional: true,
		patterns: [[/(Assembly(?:File)?Version\(")[\d.]+(\.\d+"\))/g, pkg.version]]
	},
	{
		file: `${mojoPortalFolder}/README.md`,
		optional: true,
		patterns: [[/(YAF\.NET \*\*)[\d.]+(\*\*)/, pkg.version]]
	},
	{
		file: `${mojoPortalFolder}/yaf_mojoportal/YafForum/YafForumModule.ascx`,
		optional: true,
		patterns: [[/(yaf-mojoportal\.css"\) %>\?v=)[\d.]+(")/, pkg.version]]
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
 * Reads a source file, without the byte order mark (it is only allowed at the start of the combined file).
 */
const readSource = file => fs.readFileSync(file, 'utf8').replace(/^\uFEFF/, '');

/**
 * Runs UglifyJS on the scripts ({ name: code }).
 */
function uglify(scripts, options) {
	const result = UglifyJS.minify(scripts, options);

	if (result.error) {
		const { filename, line, message } = result.error;

		throw new Error(filename ? `${filename}:${line}: ${message}` : message);
	}

	return result.code;
}

function buildScript(destination, scripts) {
	fs.writeFileSync(destination, uglify(scripts, {}));
}

function buildScripts() {
	for (const { sources, combined, minified } of bundles) {
		const code = uglify(
			Object.fromEntries(sources.map(source => [source, readSource(source)])),
			{ compress: false, mangle: false, output: { beautify: true } });

		if (combined) {
			fs.writeFileSync(combined, code);
		}

		buildScript(minified, { [combined ?? minified]: code });
	}

	buildScript('Scripts/fileUploader.min.js', { 'Scripts/fileUploader.js': readSource('Scripts/fileUploader.js') });

	console.log(`${bundles.length + 1} js files created`);
}

/**
 * Compiles a scss file, adds the vendor prefixes and minifies the result.
 */
async function buildStylesheet(stylesheet, prefixer) {
	const destination = `${stylesheet}.css`;

	// compile (sync) is much faster than compileAsync, the async version doesn't run in parallel anyway
	const compiled = sass.compile(`${stylesheet}.scss`, sassOptions);
	const prefixed = await prefixer.process(compiled.css, { from: destination, to: destination, map: false });

	for (const warning of prefixed.warnings()) {
		console.warn(`${destination}: ${warning}`);
	}

	fs.writeFileSync(destination, prefixed.css);

	const minified = new CleanCSS().minify([destination]);

	if (minified.errors.length > 0) {
		throw new Error(`${destination}: ${minified.errors.join(', ')}`);
	}

	// the themes import their web fonts from Google Fonts, these imports are kept on purpose
	for (const warning of minified.warnings.filter(w => !w.startsWith('Skipping remote @import'))) {
		console.warn(`${destination}: ${warning}`);
	}

	fs.writeFileSync(`${stylesheet}.min.css`, minified.styles);
}

async function buildStylesheets() {
	const prefixer = postcss([autoprefixer({ overrideBrowserslist: 'last 2 versions' })]);

	for (const stylesheet of stylesheets) {
		await buildStylesheet(stylesheet, prefixer);
	}

	console.log(`${stylesheets.length} css files created`);
}

function buildEmailTemplates(template, config) {
	for (const theme of themes) {
		console.log(`Build ${theme} theme ${template}`);

		execSync(
			`bootstrap-email -f Resources/${template} -d ${themesFolder}/${theme}/${template} -c ${themesFolder}/${theme}/${config}`,
			{ stdio: 'inherit' });
	}

	fs.rmSync('.sass-cache', { recursive: true, force: true });
}

/**
 * Changes a file only if its content is different, the byte order mark and the line endings are kept.
 */
function updateFile(file, update) {
	const content = fs.readFileSync(file, 'utf8');
	const updated = update(content);

	if (updated !== content) {
		fs.writeFileSync(file, updated);
		console.log(`${file} updated`);
	}
}

function updateVersions() {
	for (const { file, patterns, optional } of versionReplacements) {
		if (optional && !fs.existsSync(file)) {
			console.log(`${file} not found, skipped`);
			continue;
		}

		updateFile(file, content => patterns.reduce(
			(text, [match, version]) => text.replace(match, (_, before, after) => `${before}${version}${after}`),
			content));
	}
}

/**
 * Updates the version numbers in the manifest of the DNN module (e.g. 3.2.23 is 03.223.006151, the last part is the
 * build number, it is increased with every new version).
 */
function updateDnnVersion() {
	if (!fs.existsSync(dnnManifest)) {
		console.log(`${dnnManifest} not found, skipped`);
		return;
	}

	updateFile(dnnManifest, content => {
		const current = /<package name="YetAnotherForumDotNet" type="Module" version="(\d+\.\d+)\.(\d+)"/.exec(content);

		if (!current) {
			throw new Error('Module version not found in the DNN module manifest');
		}

		const [major, minor, patch] = pkg.version.split('.');
		const prefix = `${major.padStart(2, '0')}.${minor}${patch}`;
		const build = Number(current[2]) + (current[1] === prefix ? 0 : 1);
		const version = `${prefix}.${String(build).padStart(6, '0')}`;

		console.log(`DNN module version ${version}`);

		return content
			// the version of both modules
			.replace(
				/(<package name="(?:YetAnotherForumDotNet|YAF\.WhatsNew)" type="Module" version=")[\d.]+(")/g,
				(_, before, after) => `${before}${version}${after}`)
			// add the new version to the upgradeVersionsList of both modules
			.replace(
				/(<upgradeVersionsList>)([\s\S]*?)(\s*<\/upgradeVersionsList>)/g,
				(match, start, list, end) => list.split(',').some(v => v.trim() === version)
					? match
					: `${start}${list.replace(/,?\s*$/, '')},${version}${end}`)
			// the build number of the bootstrap bundle
			.replace(
				/(<package name="bootstrap-bundle" type="JavaScript_Library" version="\d+\.\d+\.)\d+(")/,
				(_, before, after) => `${before}${100000 + build}${after}`);
	});
}

const tasks = {
	async default() {
		buildScripts();
		await buildStylesheets();
	},

	js: buildScripts,

	css: buildStylesheets,

	updateBootstrap() {
		copyFiles('node_modules/bootstrap/scss', 'Content/bootstrap', hasExtension('.scss'));

		fs.appendFileSync('Content/bootstrap/bootstrap.scss', bootstrapExtensions);
	},

	updateBootswatchThemes() {
		copyFiles('node_modules/@w8tcha/bootswatch/dist', themesFolder, hasExtension('.scss'));
	},

	updateFontAwesome() {
		copyFiles('node_modules/@fortawesome/fontawesome-free/webfonts', 'Content/webfonts', name => name.includes('.'));
	},

	updateFlagIcons() {
		copyFiles('node_modules/flag-icons/sass', 'Content/flag-icons', hasExtension('.scss'));
		copyFiles('node_modules/flag-icons/flags', 'Content/flags', hasExtension('.svg'));

		updateFile('Content/flag-icons/_variables.scss', content => content.replaceAll('../flags', 'flags'));
	},

	updateSCEditor() {
		const dist = 'node_modules/@yafnet/sceditor/dist';

		// the content styles of the editor are in forum.css
		copyFiles(dist, 'Content', name => name === 'sceditor.min.css');
		copyFiles(`${dist}/languages`, 'Scripts/sceditor/languages', hasExtension('.js'));
		copyFiles(dist, 'Scripts/sceditor', name => name === 'sceditor.min.js');
	},

	emailTemplates() {
		buildEmailTemplates('EmailTemplate.html', 'bootstrap_email.json');
		buildEmailTemplates('DigestTopicTemplate.html', 'bootstrap_email-digest.json');
	},

	updateVersionNumber() {
		updateVersions();
		updateDnnVersion();

		console.log(`version set to ${pkg.version}`);
	}
};

async function main() {
	const name = process.argv[2] ?? 'default';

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
