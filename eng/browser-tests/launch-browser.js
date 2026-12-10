'use strict';

const { chromium, firefox, webkit } = require('playwright');

const browserTypes = new Map([
    ['chromium', chromium],
    ['firefox', firefox],
    ['webkit', webkit]
]);

async function launchBrowser() {
    const engine = process.env.BROWSER_ENGINE || 'edge';
    const launchOptions = { headless: true };

    if (engine === 'edge') {
        return chromium.launch({ ...launchOptions, channel: 'msedge' });
    }

    const browserType = browserTypes.get(engine);
    if (!browserType) {
        throw new Error(`Unsupported BROWSER_ENGINE "${engine}". Use edge, chromium, firefox, or webkit.`);
    }

    return browserType.launch(launchOptions);
}

module.exports = { launchBrowser };
