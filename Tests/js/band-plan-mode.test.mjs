// Mode chosen on a DX spot click or spectrum click: Region 2 CW segments and
// the spot's own mode (Rick W2JAZ, Log4OM stayed LSB on a CW spot, 2026-12-07).
// Run from the repo root:  node --test "Tests/js/*.test.mjs"

import { test, afterEach } from 'node:test';
import assert from 'node:assert/strict';
import { modeForHz, modeForSpotMode, autoModeForSpot } from '../../wwwroot/js/ui/band-plan.js';
import * as flex from '../../wwwroot/js/flexui/app/ui/band-plan.js';

afterEach(() => { delete globalThis.bandPlan; delete globalThis.ywcAutoModeChangeOnTune; });

test("Region 2 keeps the US CW-only segments in CW", () => {
  for (const hz of [7110000, 14120000, 21180000, 28250000]) {
    assert.equal(modeForHz(hz, 'Region2'), 'CW-U', hz);
    assert.equal(flex.modeForHz(hz, 'Region2'), 'CW-U', hz);
  }
  assert.equal(modeForHz(7125000, 'Region2'), 'LSB');
  assert.equal(modeForHz(14150000, 'Region2'), 'USB');
  assert.equal(modeForHz(7074000, 'Region2'), 'DATA-U');
});

test("Region 1 and pages without a region keep the old table", () => {
  assert.equal(modeForHz(7110000, 'Region1'), 'LSB');
  assert.equal(modeForHz(14120000), 'USB');
  globalThis.bandPlan = 'Region2';
  assert.equal(modeForHz(14120000), 'CW-U');
});

test("A spot's own mode wins over the band plan", () => {
  assert.equal(modeForSpotMode(7150000, 'CW'), 'CW-U');
  assert.equal(modeForSpotMode(7020000, 'SSB'), 'LSB');
  assert.equal(modeForSpotMode(14020000, 'SSB'), 'USB');
  assert.equal(modeForSpotMode(5357000, 'SSB'), 'USB');
  assert.equal(modeForSpotMode(14080000, 'RTTY'), 'RTTY-L');
  assert.equal(modeForSpotMode(14074000, 'FT8'), 'DATA-U');
  assert.equal(modeForSpotMode(14070000, 'PSK31'), 'DATA-U');
  assert.equal(modeForSpotMode(14070000, ''), null);
  assert.equal(autoModeForSpot(7110000, 'CW'), 'CW-U');
  assert.equal(autoModeForSpot(7110000, ''), 'LSB');
});

test("The auto-mode setting still turns it all off", () => {
  globalThis.ywcAutoModeChangeOnTune = false;
  assert.equal(autoModeForSpot(7025000, 'CW'), null);
});
