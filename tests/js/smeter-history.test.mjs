// The history panel imports the calibration engine, which needs each app's own
// calibration-tables.js beside it, so both are copied to a scratch folder with
// an empty table (as calibration-engine.test.mjs does).
import test from 'node:test';
import assert from 'node:assert/strict';
import { mkdtempSync, mkdirSync, copyFileSync, writeFileSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { join, dirname } from 'node:path';
import { fileURLToPath, pathToFileURL } from 'node:url';

const js = join(dirname(fileURLToPath(import.meta.url)), '..', '..', 'js');
const dir = mkdtempSync(join(tmpdir(), 'rwc-smeter-history-'));
for (const d of ['guages', 'calibration']) mkdirSync(join(dir, d));
writeFileSync(join(dir, 'package.json'), '{"type":"module"}');
copyFileSync(join(js, 'guages', 'smeter-history-panel.js'), join(dir, 'guages', 'smeter-history-panel.js'));
copyFileSync(join(js, 'calibration', 'calibration-engine.js'), join(dir, 'calibration', 'calibration-engine.js'));
writeFileSync(join(dir, 'calibration', 'calibration-tables.js'), 'export const defaultTables = {};\n');
const { historyTicks, levelTicks } = await import(pathToFileURL(join(dir, 'guages', 'smeter-history-panel.js')).href);
rmSync(dir, { recursive: true, force: true });

test('the time axis covers the whole window', () => {
    assert.deepEqual(historyTicks(30000), [0, 10, 20, 30]);
    assert.deepEqual(historyTicks(60000), [0, 10, 20, 30, 40, 50, 60]);
    assert.deepEqual(historyTicks(120000), [0, 30, 60, 90, 120]);
});

const pts = [[0, 'S0'], [13, 'S1'], [40, 'S3'], [67, 'S5'], [93, 'S7'], [120, 'S9'], [161, '+20'], [201, '+40'], [241, '+60']]
    .map(([raw, label]) => ({ raw, label }));

// They were at fixed heights with the label rounded down: S5 was called S3.
test('level lines are at the calibration points, thinned to fit', () => {
    assert.deepEqual(levelTicks(pts, 5), pts);                       // room for all
    const some = levelTicks(pts, 45);
    assert.deepEqual(some, [[13, 'S1'], [67, 'S5'], [120, 'S9'], [241, '+60']].map(([raw, label]) => ({ raw, label })));
    assert.deepEqual(levelTicks([], 10), []);
});
