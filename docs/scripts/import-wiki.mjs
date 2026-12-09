// Imports the GitHub wiki (https://github.com/YAFNET/YAFNET/wiki) into docs/wiki for the DocFX site:
// copies the pages, makes the wiki links (Page-Name) links to the Markdown files (Page-Name.md) and turns the
// sidebar (_Sidebar.md) into the table of contents of the guide.
//
// usage: node docs/scripts/import-wiki.mjs <wiki folder> [output folder, default docs/wiki]

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const wikiDir = process.argv[2];

if (!wikiDir || !fs.existsSync(path.join(wikiDir, 'Home.md'))) {
    console.error('usage: node import-wiki.mjs <wiki folder> [output folder]  (the wiki folder has a Home.md)');
    process.exit(1);
}

const docsDir = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const outDir = path.resolve(process.argv[3] ?? path.join(docsDir, 'wiki'));

const pages = fs.readdirSync(wikiDir)
    .filter(f => f.endsWith('.md') && !f.startsWith('_'))
    .map(f => f.slice(0, -3));

// the longest names first: a name can be the start of another one
const names = [...pages].sort((a, b) => b.length - a.length);

const escapeRegExp = s => s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');

// the links of a wiki page: (Page-Name) and (Page-Name#anchor), also the full wiki address
const linkPatterns = names.map(name => ({
    name,
    re: new RegExp(
        `\\]\\((?:https://github\\.com/YAFNET/YAFNET/wiki/)?${escapeRegExp(name)}(#[^)\\s]*)?\\)`,
        'g')
}));

const fixLinks = text => {
    for (const { name, re } of linkPatterns) {
        text = text.replace(re, (_, anchor) => `](${encodeURI(name)}.md${anchor ?? ''})`);
    }

    return text;
};

const title = name => name.replace(/-/g, ' ');

fs.rmSync(outDir, { recursive: true, force: true });
fs.mkdirSync(outDir, { recursive: true });

for (const name of pages) {
    let text = fs.readFileSync(path.join(wikiDir, `${name}.md`), 'utf8').replace(/^﻿/, '');

    // GitHub shows the page name as the title of a page without one
    if (!/^#\s/m.test(text.split('\n').find(l => l.trim() !== '') ?? '')) {
        text = `# ${title(name)}\n\n${text}`;
    }

    fs.writeFileSync(path.join(outDir, `${name}.md`), fixLinks(text));
}

// the table of contents from the sidebar: **Section** lines and * [Text](Page) items
const yamlString = s => JSON.stringify(s);
const toc = [];
let section = null;

const sidebarFile = path.join(wikiDir, '_Sidebar.md');
const sidebar = fs.existsSync(sidebarFile) ? fs.readFileSync(sidebarFile, 'utf8').split(/\r?\n/) : [];

for (const line of sidebar) {
    const heading = line.match(/^\*\*(?:\[([^\]]+)\]\(([^)]+)\))?([^*]*)\*\*\s*$/);
    const item = line.match(/^\s*[*-]\s+\[([^\]]+)\]\((.+)\)\s*$/);

    if (heading && heading[1]) {
        // the link to the home page
        toc.push({ name: 'Overview', href: 'Home.md' });
    } else if (heading) {
        section = { name: heading[3].trim(), items: [] };
        toc.push(section);
    } else if (item) {
        const target = item[2];
        const href = pages.includes(target.replace(/#.*$/, '')) ? `${encodeURI(target.replace(/#.*$/, ''))}.md` : target;

        (section?.items ?? toc).push({ name: item[1], href });
    }
}

if (!toc.some(t => t.href === 'Home.md')) {
    toc.unshift({ name: 'Overview', href: 'Home.md' });
}

const tocYaml = toc.map(t => t.items
    ? `- name: ${yamlString(t.name)}\n  items:\n${t.items.map(i => `  - name: ${yamlString(i.name)}\n    href: ${yamlString(i.href)}`).join('\n')}`
    : `- name: ${yamlString(t.name)}\n  href: ${yamlString(t.href)}`).join('\n');

fs.writeFileSync(path.join(outDir, 'toc.yml'), `${tocYaml}\n`);

console.log(`Imported ${pages.length} wiki pages into ${outDir}`);
