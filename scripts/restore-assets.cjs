'use strict';

const fs = require('node:fs');
const path = require('node:path');
const { createHash } = require('node:crypto');

const root = path.resolve(__dirname, '..');
const dependencies = JSON.parse(fs.readFileSync(path.join(root, 'package.json'), 'utf8')).dependencies;
const assets = [
    ['bootstrap', 'dist/css/bootstrap.min.css', 'Epi.Web/Content/css/bootstrap.min.css'],
    ['bootstrap', 'dist/js/bootstrap.min.js', 'Epi.Web/Scripts/bootstrapV4.min.js'],
    ['bootstrap', 'LICENSE', 'Epi.Web/Content/css/bootstrap-LICENSE.txt'],
    ['c3', 'c3.min.css', 'Epi.Web/Content/css/c3.min.css'],
    ['c3', 'c3.min.js', 'Epi.Web/Scripts/c3.min.js'],
    ['c3', 'LICENSE', 'Epi.Web/Content/css/c3-LICENSE.txt'],
    ['d3', 'dist/d3.min.js', 'Epi.Web/Scripts/d3-5.8.2.min.js'],
    ['d3', 'LICENSE', 'Epi.Web/Content/css/d3-LICENSE.txt'],
    ['jquery', 'dist/jquery.js', 'Epi.Web/Scripts/jquery-report-3.8.0.js'],
    ['jquery', 'LICENSE.txt', 'Epi.Web/Content/css/jquery-report-LICENSE.txt'],
    ['jquery-migrate', 'dist/jquery-migrate.js', 'Epi.Web/Scripts/jquery-migrate-3.6.0.js'],
    ['jquery-migrate', 'LICENSE.txt', 'Epi.Web/Content/css/jquery-migrate-LICENSE.txt'],
    ['jquery-ui-dist', 'jquery-ui.js', 'Epi.Web/Scripts/jquery-ui-report-1.13.3.js'],
    ['jquery-ui-dist', 'LICENSE.txt', 'Epi.Web/Content/css/jquery-ui-report-LICENSE.txt'],
    ['wordcloud', 'src/wordcloud2.js', 'Epi.Web/Scripts/wordcloud2.js'],
    ['wordcloud', 'LICENSE', 'Epi.Web/Content/css/wordcloud-LICENSE.txt'],
    ['xlsx', 'dist/xlsx.full.min.js', 'Epi.Web/Scripts/xlsx-0.20.3.full.min.js'],
    ['xlsx', 'LICENSE', 'Epi.Web/Content/css/xlsx-LICENSE.txt']
];

for (const packageName of new Set(assets.map(([name]) => name))) {
    const installed = JSON.parse(fs.readFileSync(path.join(root, 'node_modules', packageName, 'package.json'), 'utf8'));
    const expected = packageName === 'xlsx' ? '0.20.3' : dependencies[packageName];
    if (installed.version !== expected) {
        throw new Error(`Incorrect ${packageName} version: expected ${expected}, found ${installed.version}. Run npm ci --ignore-scripts.`);
    }
}

const vulnerableColorPattern = String.raw`\\d*\\.?\\d+`;
const patchedColorPattern = String.raw`(?:\\d*\\.)?\\d+`;
const d3 = fs.readFileSync(path.join(root, 'node_modules', 'd3', 'dist', 'd3.min.js'), 'utf8');
const patternCount = d3.split(vulnerableColorPattern).length - 1;
if (patternCount !== 2) {
    throw new Error(`Unexpected D3 5.8.2 color parser: expected two vulnerable patterns, found ${patternCount}.`);
}
// Apply the upstream ReDoS fix to the pinned D3 browser distribution.
const patchedD3 = d3.split(vulnerableColorPattern).join(patchedColorPattern);

let wordcloud = fs.readFileSync(path.join(root, 'node_modules', 'wordcloud', 'src', 'wordcloud2.js'), 'utf8');
const wordcloudDefaults = [
    [/fontFamily: '"Trebuchet MS", "Heiti TC", "\u5fae\u8edf\u6b63\u9ed1\u9ad4", ' \+\n {18}'"Arial Unicode MS", "Droid Fallback Sans", sans-serif',/, `fontFamily: '"Georgia"',`],
    ["fontWeight: 'normal'", "fontWeight: 'bold'"],
    ["color: 'random-dark'", "color: 'random-light'"],
    ['weightFactor: 1,', 'weightFactor: 18,'],
    ['gridSize: 8,', 'gridSize: 10,'],
    ['shrinkToFit: false,', 'shrinkToFit: true,'],
    ["shape: 'circle',", "shape: 'square',"]
];
for (const [pattern, replacement] of wordcloudDefaults) {
    const count = typeof pattern === 'string'
        ? wordcloud.split(pattern).length - 1
        : [...wordcloud.matchAll(new RegExp(pattern.source, 'g'))].length;
    if (count !== 1) {
        throw new Error(`Unexpected wordcloud 1.1.1 default ${pattern}: expected one occurrence, found ${count}.`);
    }
    wordcloud = wordcloud.replace(pattern, replacement);
}

const oldReportJQuery = path.join(root, 'Epi.Web/Scripts/jquery-report-1.12.4.js');
if (fs.existsSync(oldReportJQuery)) {
    const hash = createHash('sha256').update(fs.readFileSync(oldReportJQuery)).digest('hex');
    if (hash !== '430f36f9b5f21aae8cc9dca6a81c4d3d84da5175eaedcf2fdc2c226302cb3575') {
        throw new Error(`The obsolete report jQuery file was modified; review and remove it before restoring assets: ${oldReportJQuery}`);
    }
}

const oldReportUi = path.join(root, 'Epi.Web/Scripts/jquery-ui-report-1.12.1.js');
if (fs.existsSync(oldReportUi)) {
    const hash = createHash('sha256').update(fs.readFileSync(oldReportUi)).digest('hex');
    if (hash !== '4f455eb2ddf2094ee969f470f6bfac7adb4c057e8990a374e9da819e943c777d') {
        throw new Error(`The obsolete report jQuery UI file was modified; review and remove it before restoring assets: ${oldReportUi}`);
    }
}

for (const [packageName, source, destination] of assets) {
    const from = path.join(root, 'node_modules', packageName, source);
    const to = path.join(root, destination);
    fs.mkdirSync(path.dirname(to), { recursive: true });
    if (packageName === 'd3' && source === 'dist/d3.min.js') {
        fs.writeFileSync(to, patchedD3);
    } else if (packageName === 'wordcloud' && source === 'src/wordcloud2.js') {
        fs.writeFileSync(to, wordcloud);
    } else {
        fs.copyFileSync(from, to);
    }
}
if (fs.existsSync(oldReportUi)) {
    fs.unlinkSync(oldReportUi);
}
if (fs.existsSync(oldReportJQuery)) {
    fs.unlinkSync(oldReportJQuery);
}
