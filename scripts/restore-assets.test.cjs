'use strict';

const assert = require('node:assert/strict');
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');
const { spawnSync } = require('node:child_process');
const test = require('node:test');

function fixture() {
    const root = fs.mkdtempSync(path.join(os.tmpdir(), 'epi-survey-assets-'));
    const scripts = path.join(root, 'scripts');
    fs.mkdirSync(scripts);
    fs.copyFileSync(path.join(__dirname, 'restore-assets.cjs'), path.join(scripts, 'restore-assets.cjs'));
    for (const relativePath of [
        'scripts/vendor/jquery.validationEngine-3.0.0.js',
        'Epi.Web/Scripts/jquery.maskedinput-1.3.js',
        'Epi.Web/Scripts/jquery-ui-timepicker-addon.js'
    ]) {
        const source = path.resolve(__dirname, '..', relativePath);
        const destination = path.join(root, relativePath);
        fs.mkdirSync(path.dirname(destination), { recursive: true });
        fs.copyFileSync(source, destination);
    }
    fs.writeFileSync(path.join(root, 'package.json'), JSON.stringify({
        dependencies: {
            bootstrap: '4.6.2',
            c3: '0.7.15',
            d3: '5.8.2',
            jquery: '3.8.0',
            'jquery-migrate': '3.6.0',
            'jquery-ui-dist': '1.13.3',
            wordcloud: '1.1.1'
        }
    }));
    writePackage(root, 'xlsx', '0.20.3');
    writePackage(root, 'jquery-migrate', '3.6.0');
    return root;
}

function writePackage(root, name, version) {
    const directory = path.join(root, 'node_modules', name);
    fs.mkdirSync(directory, { recursive: true });
    fs.writeFileSync(path.join(directory, 'package.json'), JSON.stringify({ version }));
}

const wordcloudFixture = [
    `fontFamily: '"Trebuchet MS", "Heiti TC", "\u5fae\u8edf\u6b63\u9ed1\u9ad4", ' +`,
    `                  '"Arial Unicode MS", "Droid Fallback Sans", sans-serif',`,
    "fontWeight: 'normal',",
    "color: 'random-dark',",
    'weightFactor: 1,',
    'gridSize: 8,',
    'shrinkToFit: false,',
    "shape: 'circle',"
].join('\n');

function writeWordcloud(root, source = wordcloudFixture) {
    writePackage(root, 'wordcloud', '1.1.1');
    const script = path.join(root, 'node_modules', 'wordcloud', 'src', 'wordcloud2.js');
    fs.mkdirSync(path.dirname(script), { recursive: true });
    fs.writeFileSync(script, source);
}

test('restores pinned assets, patches D3 and preserves WordCloud defaults', () => {
    const root = fixture();
    try {
        writePackage(root, 'bootstrap', '4.6.2');
        writePackage(root, 'c3', '0.7.15');
        writePackage(root, 'd3', '5.8.2');
        writePackage(root, 'jquery', '3.8.0');
        writePackage(root, 'jquery-ui-dist', '1.13.3');
        writeWordcloud(root);
        const files = [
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
        for (const [packageName, source] of files) {
            const file = path.join(root, 'node_modules', packageName, source);
            fs.mkdirSync(path.dirname(file), { recursive: true });
            const contents = packageName === 'd3' && source === 'dist/d3.min.js'
                ? String.raw`var decimal="\\d*\\.?\\d+";var percent="\\d*\\.?\\d+";` + '\r\n'
                : `fixture:${packageName}:${source}\r\n`;
            if (packageName !== 'wordcloud' || source !== 'src/wordcloud2.js') {
                fs.writeFileSync(file, Buffer.from(contents));
            }
        }
        const result = spawnSync(process.execPath, [path.join(root, 'scripts', 'restore-assets.cjs')]);
        assert.equal(result.status, 0, String(result.stderr));
        for (const [packageName, source, destination] of files) {
            const restored = fs.readFileSync(path.join(root, destination));
            const original = fs.readFileSync(path.join(root, 'node_modules', packageName, source));
            if (packageName === 'd3' && source === 'dist/d3.min.js') {
                const expected = original.toString('utf8')
                    .replaceAll(String.raw`\\d*\\.?\\d+`, String.raw`(?:\\d*\\.)?\\d+`);
                assert.equal(restored.toString('utf8'), expected);
                assert.equal(restored.toString('utf8').includes(String.raw`\\d*\\.?\\d+`), false);
            } else if (packageName === 'wordcloud' && source === 'src/wordcloud2.js') {
                assert.equal(restored.toString('utf8'), [
                    `fontFamily: '"Georgia"',`,
                    "fontWeight: 'bold',",
                    "color: 'random-light',",
                    'weightFactor: 18,',
                    'gridSize: 10,',
                    'shrinkToFit: true,',
                    "shape: 'square',"
                ].join('\n'));
            } else {
                assert.deepEqual(restored, original);
            }
        }

        const managerValidation = fs.readFileSync(
            path.join(root, 'Epi.Web/Scripts/jquery.validationEngine-manager-3.0.0.js'),
            'utf8'
        );
        assert.match(managerValidation, /Inline Form Validation Engine 3\.0\.0/);
        assert.match(managerValidation, /function trimString\(value\)/);
        assert.doesNotMatch(managerValidation, /\$\.trim\(|\.bind\s*\(|\.(?:focus|submit)\s*\(\s*\)/);

        const managerMask = fs.readFileSync(
            path.join(root, 'Epi.Web/Scripts/jquery.maskedinput-manager-1.3.js'),
            'utf8'
        );
        assert.match(managerMask, /\$\.browser && \$\.browser\.msie/);
        assert.doesNotMatch(managerMask, /\.bind\s*\(|input\.change\s*\(/);

        const managerTimepicker = fs.readFileSync(
            path.join(root, 'Epi.Web/Scripts/jquery-ui-timepicker-addon-manager.js'),
            'utf8'
        );
        assert.doesNotMatch(managerTimepicker, /\$\.isFunction|\$\.trim\(|\.bind\s*\(|\.change\s*\(|\.click\s*\(\s*\)|\.focus\s*\(/);

        for (const source of [managerValidation, managerMask, managerTimepicker]) {
            assert.doesNotMatch(source, /[ \t]+\r?$/m);
            assert.doesNotMatch(source, /^ +\t/m);
            assert.match(source, /\n$/);
        }
    } finally {
        fs.rmSync(root, { recursive: true, force: true });
    }
});

test('rejects a modified pinned ValidationEngine source before copying assets', () => {
    const root = fixture();
    try {
        for (const [name, version] of [
            ['bootstrap', '4.6.2'],
            ['c3', '0.7.15'],
            ['d3', '5.8.2'],
            ['jquery', '3.8.0'],
            ['jquery-ui-dist', '1.13.3'],
            ['wordcloud', '1.1.1']
        ]) {
            writePackage(root, name, version);
        }
        const d3 = path.join(root, 'node_modules', 'd3', 'dist', 'd3.min.js');
        fs.mkdirSync(path.dirname(d3), { recursive: true });
        fs.writeFileSync(d3, String.raw`var decimal="\\d*\\.?\\d+";var percent="\\d*\\.?\\d+";`);
        fs.appendFileSync(
            path.join(root, 'scripts/vendor/jquery.validationEngine-3.0.0.js'),
            '\n// modified source\n'
        );

        const result = spawnSync(process.execPath, [path.join(root, 'scripts', 'restore-assets.cjs')]);
        assert.notEqual(result.status, 0);
        assert.match(String(result.stderr), /vendored ValidationEngine 3\.0\.0 source is modified/);
        assert.equal(fs.existsSync(path.join(root, 'Epi.Web/Scripts/bootstrapV4.min.js')), false);
    } finally {
        fs.rmSync(root, { recursive: true, force: true });
    }
});

test('rejects stale SheetJS before copying assets', () => {
    const root = fixture();
    try {
        writePackage(root, 'bootstrap', '4.6.2');
        writePackage(root, 'c3', '0.7.15');
        writePackage(root, 'd3', '5.8.2');
        writePackage(root, 'jquery', '3.8.0');
        writePackage(root, 'jquery-ui-dist', '1.13.3');
        writePackage(root, 'wordcloud', '1.1.1');
        writePackage(root, 'xlsx', '0.18.5');
        const result = spawnSync(process.execPath, [path.join(root, 'scripts', 'restore-assets.cjs')]);
        assert.notEqual(result.status, 0);
        assert.match(String(result.stderr), /Incorrect xlsx version: expected 0\.20\.3, found 0\.18\.5/);
        assert.equal(fs.existsSync(path.join(root, 'Epi.Web/Scripts/bootstrapV4.min.js')), false);
    } finally {
        fs.rmSync(root, { recursive: true, force: true });
    }
});

test('rejects an unexpected D3 parser layout instead of copying it unchanged', () => {
    const root = fixture();
    try {
        writePackage(root, 'bootstrap', '4.6.2');
        writePackage(root, 'c3', '0.7.15');
        writePackage(root, 'd3', '5.8.2');
        writePackage(root, 'jquery', '3.8.0');
        writePackage(root, 'jquery-ui-dist', '1.13.3');
        writePackage(root, 'wordcloud', '1.1.1');
        for (const [packageName, source] of [
            ['bootstrap', 'dist/css/bootstrap.min.css'],
            ['bootstrap', 'dist/js/bootstrap.min.js'],
            ['bootstrap', 'LICENSE'],
            ['c3', 'c3.min.css'],
            ['c3', 'c3.min.js'],
            ['c3', 'LICENSE'],
            ['d3', 'LICENSE']
        ]) {
            const file = path.join(root, 'node_modules', packageName, source);
            fs.mkdirSync(path.dirname(file), { recursive: true });
            fs.writeFileSync(file, 'fixture');
        }
        const d3 = path.join(root, 'node_modules', 'd3', 'dist', 'd3.min.js');
        fs.mkdirSync(path.dirname(d3), { recursive: true });
        fs.writeFileSync(d3, 'unexpected D3 parser');
        const result = spawnSync(process.execPath, [path.join(root, 'scripts', 'restore-assets.cjs')]);
        assert.notEqual(result.status, 0);
        assert.match(String(result.stderr), /expected two vulnerable patterns/);
        assert.equal(fs.existsSync(path.join(root, 'Epi.Web/Scripts/bootstrapV4.min.js')), false);
        const existing = path.join(root, 'Epi.Web', 'Scripts', 'd3-5.8.2.min.js');
        fs.mkdirSync(path.dirname(existing), { recursive: true });
        fs.writeFileSync(existing, 'previously generated content');
        const retry = spawnSync(process.execPath, [path.join(root, 'scripts', 'restore-assets.cjs')]);
        assert.notEqual(retry.status, 0);
        assert.equal(fs.readFileSync(existing, 'utf8'), 'previously generated content');
    } finally {
        fs.rmSync(root, { recursive: true, force: true });
    }
});

test('fails when the npm package has not been restored', () => {
    const root = fixture();
    try {
        const result = spawnSync(process.execPath, [path.join(root, 'scripts', 'restore-assets.cjs')]);
        assert.notEqual(result.status, 0);
        assert.match(String(result.stderr), /ENOENT/);
    } finally {
        fs.rmSync(root, { recursive: true, force: true });
    }
});

test('rejects a stale Bootstrap installation before copying assets', () => {
    const root = fixture();
    try {
        writePackage(root, 'bootstrap', '4.2.1');
        const result = spawnSync(process.execPath, [path.join(root, 'scripts', 'restore-assets.cjs')]);
        assert.notEqual(result.status, 0);
        assert.match(String(result.stderr), /Incorrect bootstrap version: expected 4\.6\.2, found 4\.2\.1/);
        assert.equal(fs.existsSync(path.join(root, 'Epi.Web/Scripts/bootstrapV4.min.js')), false);
    } finally {
        fs.rmSync(root, { recursive: true, force: true });
    }
});

test('rejects missing report jQuery UI before copying assets', () => {
    const root = fixture();
    try {
        writePackage(root, 'bootstrap', '4.6.2');
        writePackage(root, 'c3', '0.7.15');
        writePackage(root, 'd3', '5.8.2');
        writePackage(root, 'jquery', '3.8.0');
        const result = spawnSync(process.execPath, [path.join(root, 'scripts', 'restore-assets.cjs')]);
        assert.notEqual(result.status, 0);
        assert.match(String(result.stderr), /jquery-ui-dist/);
        assert.equal(fs.existsSync(path.join(root, 'Epi.Web/Scripts/bootstrapV4.min.js')), false);
    } finally {
        fs.rmSync(root, { recursive: true, force: true });
    }
});

test('rejects a stale report jQuery UI installation before copying assets', () => {
    const root = fixture();
    try {
        writePackage(root, 'bootstrap', '4.6.2');
        writePackage(root, 'c3', '0.7.15');
        writePackage(root, 'd3', '5.8.2');
        writePackage(root, 'jquery', '3.8.0');
        writePackage(root, 'jquery-ui-dist', '1.12.1');
        const result = spawnSync(process.execPath, [path.join(root, 'scripts', 'restore-assets.cjs')]);
        assert.notEqual(result.status, 0);
        assert.match(String(result.stderr), /Incorrect jquery-ui-dist version: expected 1\.13\.3, found 1\.12\.1/);
        assert.equal(fs.existsSync(path.join(root, 'Epi.Web/Scripts/bootstrapV4.min.js')), false);
    } finally {
        fs.rmSync(root, { recursive: true, force: true });
    }
});

test('rejects a stale report jQuery installation before copying assets', () => {
    const root = fixture();
    try {
        writePackage(root, 'bootstrap', '4.6.2');
        writePackage(root, 'c3', '0.7.15');
        writePackage(root, 'd3', '5.8.2');
        writePackage(root, 'jquery', '1.12.4');
        writePackage(root, 'jquery-ui-dist', '1.13.3');
        const result = spawnSync(process.execPath, [path.join(root, 'scripts', 'restore-assets.cjs')]);
        assert.notEqual(result.status, 0);
        assert.match(String(result.stderr), /Incorrect jquery version: expected 3\.8\.0, found 1\.12\.4/);
        assert.equal(fs.existsSync(path.join(root, 'Epi.Web/Scripts/bootstrapV4.min.js')), false);
    } finally {
        fs.rmSync(root, { recursive: true, force: true });
    }
});

test('rejects a stale jQuery Migrate installation before copying assets', () => {
    const root = fixture();
    try {
        writePackage(root, 'bootstrap', '4.6.2');
        writePackage(root, 'c3', '0.7.15');
        writePackage(root, 'd3', '5.8.2');
        writePackage(root, 'jquery', '3.8.0');
        writePackage(root, 'jquery-migrate', '3.4.0');
        writePackage(root, 'jquery-ui-dist', '1.13.3');
        const result = spawnSync(process.execPath, [path.join(root, 'scripts', 'restore-assets.cjs')]);
        assert.notEqual(result.status, 0);
        assert.match(String(result.stderr), /Incorrect jquery-migrate version: expected 3\.6\.0, found 3\.4\.0/);
        assert.equal(fs.existsSync(path.join(root, 'Epi.Web/Scripts/bootstrapV4.min.js')), false);
    } finally {
        fs.rmSync(root, { recursive: true, force: true });
    }
});

test('preserves a modified obsolete report jQuery asset', () => {
    const root = fixture();
    try {
        writePackage(root, 'bootstrap', '4.6.2');
        writePackage(root, 'c3', '0.7.15');
        writePackage(root, 'd3', '5.8.2');
        writePackage(root, 'jquery', '3.8.0');
        writePackage(root, 'jquery-ui-dist', '1.13.3');
        writeWordcloud(root);
        const d3 = path.join(root, 'node_modules', 'd3', 'dist', 'd3.min.js');
        fs.mkdirSync(path.dirname(d3), { recursive: true });
        fs.writeFileSync(d3, String.raw`\\d*\\.?\\d+ \\d*\\.?\\d+`);
        const old = path.join(root, 'Epi.Web', 'Scripts', 'jquery-report-1.12.4.js');
        fs.mkdirSync(path.dirname(old), { recursive: true });
        fs.writeFileSync(old, 'customized old file');
        const result = spawnSync(process.execPath, [path.join(root, 'scripts', 'restore-assets.cjs')]);
        assert.notEqual(result.status, 0);
        assert.match(String(result.stderr), /obsolete report jQuery file was modified/);
        assert.equal(fs.readFileSync(old, 'utf8'), 'customized old file');
        assert.equal(fs.existsSync(path.join(root, 'Epi.Web', 'Scripts', 'jquery-report-3.8.0.js')), false);
    } finally {
        fs.rmSync(root, { recursive: true, force: true });
    }
});

test('preserves a modified obsolete report jQuery UI asset', () => {
    const root = fixture();
    try {
        writePackage(root, 'bootstrap', '4.6.2');
        writePackage(root, 'c3', '0.7.15');
        writePackage(root, 'd3', '5.8.2');
        writePackage(root, 'jquery', '3.8.0');
        writePackage(root, 'jquery-ui-dist', '1.13.3');
        writeWordcloud(root);
        const d3 = path.join(root, 'node_modules', 'd3', 'dist', 'd3.min.js');
        fs.mkdirSync(path.dirname(d3), { recursive: true });
        fs.writeFileSync(d3, String.raw`\\d*\\.?\\d+ \\d*\\.?\\d+`);
        const old = path.join(root, 'Epi.Web', 'Scripts', 'jquery-ui-report-1.12.1.js');
        fs.mkdirSync(path.dirname(old), { recursive: true });
        fs.writeFileSync(old, 'customized old file');
        const result = spawnSync(process.execPath, [path.join(root, 'scripts', 'restore-assets.cjs')]);
        assert.notEqual(result.status, 0);
        assert.match(String(result.stderr), /obsolete report jQuery UI file was modified/);
        assert.equal(fs.readFileSync(old, 'utf8'), 'customized old file');
        assert.equal(fs.existsSync(path.join(root, 'Epi.Web', 'Scripts', 'jquery-ui-report-1.13.3.js')), false);
    } finally {
        fs.rmSync(root, { recursive: true, force: true });
    }
});

for (const [description, source, expected] of [
    ['changed grid size', wordcloudFixture.replace('gridSize: 8,', 'gridSize: 9,'), /default gridSize/],
    ['duplicate grid size', `${wordcloudFixture}\ngridSize: 8,`, /default gridSize/],
    ['changed font family', wordcloudFixture.replace('Trebuchet MS', 'Other Font'), /default \/fontFamily/]
]) {
    test(`rejects WordCloud ${description} before overwriting assets`, () => {
        const root = fixture();
        try {
            writePackage(root, 'bootstrap', '4.6.2');
            writePackage(root, 'c3', '0.7.15');
            writePackage(root, 'd3', '5.8.2');
            writePackage(root, 'jquery', '3.8.0');
            writePackage(root, 'jquery-ui-dist', '1.13.3');
            writeWordcloud(root, source);
            const d3 = path.join(root, 'node_modules', 'd3', 'dist', 'd3.min.js');
            fs.mkdirSync(path.dirname(d3), { recursive: true });
            fs.writeFileSync(d3, String.raw`\\d*\\.?\\d+ \\d*\\.?\\d+`);
            const existing = path.join(root, 'Epi.Web', 'Scripts', 'wordcloud2.js');
            fs.mkdirSync(path.dirname(existing), { recursive: true });
            fs.writeFileSync(existing, 'previously generated content');
            const result = spawnSync(process.execPath, [path.join(root, 'scripts', 'restore-assets.cjs')]);
            assert.notEqual(result.status, 0);
            assert.match(String(result.stderr), expected);
            assert.equal(fs.readFileSync(existing, 'utf8'), 'previously generated content');
            assert.equal(fs.existsSync(path.join(root, 'Epi.Web', 'Scripts', 'bootstrapV4.min.js')), false);
        } finally {
            fs.rmSync(root, { recursive: true, force: true });
        }
    });
}

test('fails when C3 is missing even if Bootstrap is present', () => {
    const root = fixture();
    try {
        writePackage(root, 'bootstrap', '4.6.2');
        for (const source of ['dist/css/bootstrap.min.css', 'dist/js/bootstrap.min.js', 'LICENSE']) {
            const file = path.join(root, 'node_modules', 'bootstrap', source);
            fs.mkdirSync(path.dirname(file), { recursive: true });
            fs.writeFileSync(file, 'fixture');
        }
        const result = spawnSync(process.execPath, [path.join(root, 'scripts', 'restore-assets.cjs')]);
        assert.notEqual(result.status, 0);
        assert.match(String(result.stderr), /c3/);
    } finally {
        fs.rmSync(root, { recursive: true, force: true });
    }
});

test('fails when D3 is missing even if Bootstrap and C3 are present', () => {
    const root = fixture();
    try {
        writePackage(root, 'bootstrap', '4.6.2');
        writePackage(root, 'c3', '0.7.15');
        for (const [packageName, source] of [
            ['bootstrap', 'dist/css/bootstrap.min.css'],
            ['bootstrap', 'dist/js/bootstrap.min.js'],
            ['bootstrap', 'LICENSE'],
            ['c3', 'c3.min.css'],
            ['c3', 'c3.min.js'],
            ['c3', 'LICENSE']
        ]) {
            const file = path.join(root, 'node_modules', packageName, source);
            fs.mkdirSync(path.dirname(file), { recursive: true });
            fs.writeFileSync(file, 'fixture');
        }
        const result = spawnSync(process.execPath, [path.join(root, 'scripts', 'restore-assets.cjs')]);
        assert.notEqual(result.status, 0);
        assert.match(String(result.stderr), /d3/);
    } finally {
        fs.rmSync(root, { recursive: true, force: true });
    }
});

test('rejects a stale D3 installation before copying assets', () => {
    const root = fixture();
    try {
        writePackage(root, 'bootstrap', '4.6.2');
        writePackage(root, 'c3', '0.7.15');
        writePackage(root, 'd3', '5.16.0');
        const result = spawnSync(process.execPath, [path.join(root, 'scripts', 'restore-assets.cjs')]);
        assert.notEqual(result.status, 0);
        assert.match(String(result.stderr), /Incorrect d3 version: expected 5\.8\.2, found 5\.16\.0/);
        assert.equal(fs.existsSync(path.join(root, 'Epi.Web/Scripts/bootstrapV4.min.js')), false);
    } finally {
        fs.rmSync(root, { recursive: true, force: true });
    }
});

test('generated D3 parses colors and rejects an adversarial color promptly', () => {
    const d3 = path.join(__dirname, '..', 'Epi.Web', 'Scripts', 'd3-5.8.2.min.js');
    const source = fs.readFileSync(d3, 'utf8');
    assert.equal(source.includes(String.raw`\\d*\\.?\\d+`), false);
    assert.equal(source.split(String.raw`(?:\\d*\\.)?\\d+`).length - 1, 2);
    const program = `
        const assert = require('node:assert/strict');
        const d3 = require(process.argv[1]);
        assert.equal(d3.color('rgb(10%, 20%, 30%)').toString(), 'rgb(26, 51, 77)');
        assert.equal(d3.color('rgba(10, 20, 30, .5)').toString(), 'rgba(10, 20, 30, 0.5)');
        assert.equal(d3.color('hsl(120, 50%, 50%)').toString(), 'rgb(64, 191, 64)');
        assert.equal(d3.color('rgb(' + '1'.repeat(20000) + '%,0%,0%)x'), null);
    `;
    const result = spawnSync(process.execPath, ['-e', program, d3], { timeout: 5000 });
    assert.equal(result.error, undefined, result.error && result.error.message);
    assert.equal(result.status, 0, String(result.stderr));
});
