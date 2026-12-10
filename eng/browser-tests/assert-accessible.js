'use strict';

const assert = require('node:assert/strict');
const AxeBuilder = require('@axe-core/playwright').default;

async function assertAccessible(page, label) {
    const results = await new AxeBuilder({ page })
        .withTags(['wcag2a', 'wcag2aa', 'wcag21a', 'wcag21aa', 'wcag22aa'])
        .analyze();
    const highImpact = results.violations.filter(violation =>
        violation.impact === 'critical' || violation.impact === 'serious');
    const details = highImpact.map(violation => {
        const nodes = violation.nodes.slice(0, 3).map(node =>
            `${node.target.join(', ')} - ${(node.failureSummary || '').replace(/\s+/g, ' ').trim()}`);
        const remaining = violation.nodes.length > nodes.length
            ? `; and ${violation.nodes.length - nodes.length} more`
            : '';
        return `${violation.id} (${violation.impact}, ${violation.nodes.length} nodes): ${violation.help}; ${nodes.join('; ')}${remaining}`;
    });
    assert.deepEqual(
        details,
        [],
        `${label} has serious or critical accessibility violations: ${details.join('; ')}`
    );
    console.log(`PASS: ${label} has no serious or critical accessibility violations (${results.violations.length} lower-impact violations)`);
}

module.exports = { assertAccessible };
