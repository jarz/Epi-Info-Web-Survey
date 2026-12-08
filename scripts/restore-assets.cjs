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
    ['jquery-ui-dist', 'jquery-ui.min.css', 'Epi.Web/Content/css/jquery-ui-manager/jquery-ui.min.css'],
    ['jquery-ui-dist', 'images/ui-icons_444444_256x240.png', 'Epi.Web/Content/css/jquery-ui-manager/images/ui-icons_444444_256x240.png'],
    ['jquery-ui-dist', 'images/ui-icons_555555_256x240.png', 'Epi.Web/Content/css/jquery-ui-manager/images/ui-icons_555555_256x240.png'],
    ['jquery-ui-dist', 'images/ui-icons_777620_256x240.png', 'Epi.Web/Content/css/jquery-ui-manager/images/ui-icons_777620_256x240.png'],
    ['jquery-ui-dist', 'images/ui-icons_777777_256x240.png', 'Epi.Web/Content/css/jquery-ui-manager/images/ui-icons_777777_256x240.png'],
    ['jquery-ui-dist', 'images/ui-icons_cc0000_256x240.png', 'Epi.Web/Content/css/jquery-ui-manager/images/ui-icons_cc0000_256x240.png'],
    ['jquery-ui-dist', 'images/ui-icons_ffffff_256x240.png', 'Epi.Web/Content/css/jquery-ui-manager/images/ui-icons_ffffff_256x240.png'],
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

function replaceExactly(source, search, replacement, expectedCount, description) {
    const count = source.split(search).length - 1;
    if (count !== expectedCount) {
        throw new Error(`Unexpected ${description}: expected ${expectedCount} occurrence(s), found ${count}.`);
    }
    return source.split(search).join(replacement);
}

function normalizeGeneratedCompatibilitySource(source) {
    return source
        .replace(/[ \t]+(?=\r?$)/gm, '')
        .replace(/^[ ]+(?=\t)/gm, '')
        .replace(/[ \t\r\n]+$/, '\n');
}

const validationEngineVendorPath = path.join(root, 'scripts/vendor/jquery.validationEngine-3.0.0.js');
const validationEngineVendor = fs.readFileSync(validationEngineVendorPath);
const validationEngineVendorHash = createHash('sha256').update(validationEngineVendor).digest('hex');
if (validationEngineVendorHash !== '9fb7d912258a6ffc1bfcbe207ade8d4537302ee4019453d02ee23b32855963e8') {
    throw new Error(`The vendored ValidationEngine 3.0.0 source is modified: ${validationEngineVendorPath}`);
}

let managerValidationEngine = validationEngineVendor.toString('utf8');
managerValidationEngine = replaceExactly(
    managerValidationEngine,
    '"use strict";',
    '"use strict";\n\tfunction trimString(value) {\n\t\treturn value == null ? "" : String(value).trim();\n\t}',
    1,
    'ValidationEngine strict-mode marker'
);
managerValidationEngine = replaceExactly(managerValidationEngine, '$.trim(', 'trimString(', 4, 'ValidationEngine trim calls');
managerValidationEngine = replaceExactly(
    managerValidationEngine,
    '$(window).bind("resize"',
    '$(window).on("resize"',
    1,
    'ValidationEngine resize binding'
);
managerValidationEngine = replaceExactly(
    managerValidationEngine,
    'first_err.focus();',
    'first_err.trigger("focus");',
    3,
    'ValidationEngine invalid-field focus'
);
managerValidationEngine = replaceExactly(
    managerValidationEngine,
    'field.closest("form").submit();',
    'field.closest("form").trigger("submit");',
    1,
    'ValidationEngine form submission'
);

const maskedInputSource = fs.readFileSync(path.join(root, 'Epi.Web/Scripts/jquery.maskedinput-1.3.js'), 'utf8');
let managerMaskedInput = replaceExactly(
    maskedInputSource,
    '$.browser.msie',
    '$.browser && $.browser.msie',
    2,
    'Masked Input browser checks'
);
managerMaskedInput = replaceExactly(managerMaskedInput, '.bind(', '.on(', 5, 'Masked Input event bindings');
managerMaskedInput = replaceExactly(
    managerMaskedInput,
    'input.change();',
    'input.trigger("change");',
    1,
    'Masked Input change trigger'
);

let managerTimepicker = fs.readFileSync(path.join(root, 'Epi.Web/Scripts/jquery-ui-timepicker-addon.js'), 'utf8');
for (const callback of ['beforeShow', 'onChangeMonthYear', 'onClose']) {
    managerTimepicker = replaceExactly(
        managerTimepicker,
        `$.isFunction(o.${callback})`,
        `(o && typeof o.${callback} === "function")`,
        1,
        `timepicker ${callback} callback check`
    );
}
managerTimepicker = replaceExactly(
    managerTimepicker,
    'this.timezone_select.change(function() {',
    'this.timezone_select.on(\'change\', function() {',
    1,
    'timepicker timezone change binding'
);
managerTimepicker = replaceExactly(
    managerTimepicker,
    '.focus(function',
    '.on(\'focus\', function',
    1,
    'timepicker focus binding'
);
managerTimepicker = replaceExactly(managerTimepicker, '.bind(', '.on(', 4, 'timepicker slider bindings');
managerTimepicker = replaceExactly(
    managerTimepicker,
    '.click(function() {',
    '.on(\'click\', function() {',
    4,
    'timepicker click bindings'
);
managerTimepicker = replaceExactly(
    managerTimepicker,
    '$.trim(tmptime)',
    'String(tmptime == null ? "" : tmptime).trim()',
    1,
    'timepicker trim call'
);
managerTimepicker = replaceExactly(
    managerTimepicker,
    "$( '.ui-datepicker-today', $dp).click();",
    "$( '.ui-datepicker-today', $dp).trigger('click');",
    1,
    'timepicker datepicker click trigger'
);

const managerValidationEnginePath = path.join(root, 'Epi.Web/Scripts/jquery.validationEngine-manager-3.0.0.js');
const managerMaskedInputPath = path.join(root, 'Epi.Web/Scripts/jquery.maskedinput-manager-1.3.js');
const managerTimepickerPath = path.join(root, 'Epi.Web/Scripts/jquery-ui-timepicker-addon-manager.js');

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
for (const [destination, contents] of [
    [managerValidationEnginePath, managerValidationEngine],
    [managerMaskedInputPath, managerMaskedInput],
    [managerTimepickerPath, managerTimepicker]
]) {
    fs.mkdirSync(path.dirname(destination), { recursive: true });
    fs.writeFileSync(destination, normalizeGeneratedCompatibilitySource(contents));
}
if (fs.existsSync(oldReportUi)) {
    fs.unlinkSync(oldReportUi);
}
if (fs.existsSync(oldReportJQuery)) {
    fs.unlinkSync(oldReportJQuery);
}
