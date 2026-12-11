// DX spot labels on the Radio page spectrum: no label over another, newest
// first (Rick W2JAZ, 2026-12-11: callsigns didn't always show).
// Run from the repo root:  node --test "Tests/js/*.test.mjs"

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { layoutSpotLabels, spotLabelRows } from '../../core/js/radio-panel/panel-math.js';

const at = s => s.pos;

test("spots close together go in different rows", () => {
  const out = layoutSpotLabels([{ call: 'AA9ZZZ', pos: 50 }, { call: 'AA9ZZY', pos: 51 }, { call: 'AA9ZZX', pos: 52 }], at, 1000);
  assert.deepEqual(out.map(o => o.row), [0, 1, 2]);
});

test("spots far apart share the top row", () => {
  const out = layoutSpotLabels([{ call: 'AA9ZZZ', pos: 20 }, { call: 'AA9ZZY', pos: 50 }, { call: 'AA9ZZX', pos: 80 }], at, 1000);
  assert.deepEqual(out.map(o => o.row), [0, 0, 0]);
});

test("with no room the oldest is left off, never drawn on top", () => {
  const spots = Array.from({ length: 6 }, (_, i) => ({ call: 'AA9ZZ' + i, pos: 50 }));
  const out = layoutSpotLabels(spots, at, 1000, 4);
  assert.deepEqual(out.map(o => o.sp.call), ['AA9ZZ0', 'AA9ZZ1', 'AA9ZZ2', 'AA9ZZ3']);
});

test("off the edges is not drawn", () => {
  assert.equal(layoutSpotLabels([{ call: 'AA9ZZZ', pos: 1 }, { call: 'AA9ZZY', pos: 99 }], at, 1000).length, 0);
});

test("rows follow the height, 4 to 8", () => {
  assert.equal(spotLabelRows(0), 4);
  assert.equal(spotLabelRows(150), 4);
  assert.equal(spotLabelRows(300), 8);
  assert.equal(spotLabelRows(2000), 8);
});
