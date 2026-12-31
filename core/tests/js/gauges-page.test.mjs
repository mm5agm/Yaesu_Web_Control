// The Gauges page: what each gauge shows for what the hub sends, what the operator's
// choices become on another radio, and that the page sends nothing to the radio.
//
// Run from the core repo root:  node --test "tests/js/*.test.mjs"

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readdirSync, readFileSync } from 'node:fs';
import { choicesFrom, putGauge, screenIn } from '../../js/gauges-page/gauge-choices.js';
import { columnsFor, gaugeSvg, needleAt } from '../../js/gauges-page/gauge-draw.js';
import { createReadings } from '../../js/gauges-page/gauge-readings.js';

const GAUGES = [
    { id: 's', prop: 'SMeterA', peak: true, read: raw => ({ f: raw / 100, text: 'S' + raw }) },
    { id: 'po', prop: 'PowerMeter', tx: true, average: 4, rest: '0 W', read: (raw, { full }) => ({ f: raw / full, text: raw + ' W', value: raw }) },
    { id: 'swr', prop: 'SWRMeter', tx: true, average: 3, needs: { id: 'po', min: 1 }, read: raw => ({ f: raw / 10, text: raw.toFixed(1) }) },
    { id: 'vdd', prop: 'VDDMeter', read: raw => (raw > 0 ? { f: raw / 20, text: raw + ' V' } : null) },
];
const place = { full: 100 };
function readings() {
    const r = createReadings(GAUGES);
    let now = 0;
    return { ...r, tick: (n = 1) => { for (let i = 0; i < n; i++) r.tick(place, now += 100); }, text: id => r.get(id).text };
}

test('nothing is shown until the radio has said something', () => {
    const r = readings();
    r.tick();
    assert.deepEqual(['s', 'swr', 'vdd'].map(r.text), ['--', '--', '--']);
    r.take('SMeterA', 0);
    r.tick();
    assert.equal(r.text('s'), 'S0');
});

test('transmit gauges rest on receive and start afresh at each over', () => {
    const r = readings();
    r.take('PowerMeter', { value: 80, isTransmitting: false });
    r.take('SWRMeter', 2);
    r.tick();
    assert.equal(r.text('po'), '0 W');
    assert.equal(r.text('swr'), '--');
    r.transmitting(true);
    r.tick();
    assert.equal(r.text('po'), '80 W');
    assert.equal(r.text('swr'), '2.0');
    r.transmitting(false);
    r.tick();
    assert.equal(r.text('po'), '0 W');
    assert.equal(r.text('swr'), '--');
    r.take('PowerMeter', 0);
    r.transmitting(true);
    r.tick();
    r.take('PowerMeter', 40);
    r.tick();
    assert.equal(r.text('po'), '40 W');       // the last over's 80 is not averaged in
});

test('a meter that stops changing settles on its own value', () => {
    const r = readings();
    r.transmitting(true);
    r.take('PowerMeter', 20);
    r.tick(6);
    r.take('PowerMeter', 60);
    r.tick();
    assert.equal(r.text('po'), '30 W');
    r.tick(3);
    assert.equal(r.text('po'), '60 W');
});

test('SWR is held while there is too little power to measure it', () => {
    const r = readings();
    r.transmitting(true);
    r.take('SWRMeter', 5);
    r.tick();
    assert.equal(r.text('swr'), '--');
    r.take('PowerMeter', 50);
    r.take('SWRMeter', 1.5);
    r.tick();
    assert.equal(r.text('swr'), '1.5');
    r.take('PowerMeter', 0);
    r.take('SWRMeter', 9);
    r.tick(5);
    assert.equal(r.text('swr'), '1.5');
});

test('a bad reading leaves the last good one, and a peak is held two seconds', () => {
    const r = readings();
    r.take('VDDMeter', 13);
    r.take('SMeterA', 80);
    r.tick();
    r.take('VDDMeter', 0);
    r.take('SMeterA', 20);
    r.tick();
    assert.equal(r.text('vdd'), '13 V');
    assert.equal(r.get('s').peak, 0.8);
    r.tick(20);
    assert.equal(r.get('s').peak, 0.2);
    r.take('SMeterA', 500);
    r.tick();
    assert.equal(r.get('s').f, 1);
});

test('choices fit the radio: its own gauges, each once, five to start with', () => {
    const ids = ['s', 'po', 'swr', 'alc', 'vdd', 'id', 'comp'];
    assert.deepEqual(choicesFrom(null, ids), { n: 5, style: 'round', face: 'dark', needle: 'smooth', show: ids.slice(0, 6) });
    const kept = JSON.stringify({ n: 3, style: 'linear', face: 'pink', needle: 'slow', show: ['temp', 'comp', 'comp', 's'] });
    assert.deepEqual(choicesFrom(kept, ids), { n: 3, style: 'linear', face: 'dark', needle: 'slow', show: ['comp', 's', 'po', 'swr', 'alc', 'vdd'] });
    assert.equal(choicesFrom(kept, ['s', 'po']).n, 2);
    assert.equal(choicesFrom('{nonsense', ['s', 'po']).n, 2);
    assert.equal(choicesFrom('null', ids).n, 5);
});

test('choosing a gauge already on screen swaps the two', () => {
    assert.deepEqual(putGauge(['a', 'b', 'c'], 0, 'c'), ['c', 'b', 'a']);
    assert.deepEqual(putGauge(['a', 'b', 'c'], 1, 'z'), ['a', 'z', 'c']);
    assert.deepEqual(putGauge(['a', 'b'], 1, 'b'), ['a', 'b']);
});

test('the address picks the screen', () => {
    assert.deepEqual(['', '#screen-1', '#screen-3', '#screen-4', undefined].map(screenIn), [1, 1, 3, 1, 1]);
});

test('the needle runs from one end of the scale to the other', () => {
    assert.equal(needleAt('round', 0), 'rotate(-68.00 200 208)');
    assert.equal(needleAt('round', 0.5), 'rotate(0.00 200 208)');
    assert.equal(needleAt('round', 1), 'rotate(68.00 200 208)');
    assert.match(needleAt('linear', 1), /scale\(0\.0000 1\)$/);
    for (const style of ['round', 'linear']) {
        const svg = gaugeSvg(style, { name: 'A & B', zones: [[0, 'g'], [0.5, 'r']], peak: true }, ['0', '1', '2']);
        assert.ok(svg.includes('A &amp; B') && svg.includes('var(--g)') && svg.includes('var(--r)') && svg.includes('class="gp-note"') && !svg.includes('NaN'));
    }
});

test('gauges fill a wide screen side by side and a tall one in a column', () => {
    assert.equal(columnsFor(1340, 640, 5, 'round'), 3);
    assert.equal(columnsFor(390, 640, 3, 'round'), 1);
    assert.equal(columnsFor(1340, 640, 2, 'linear'), 1);
});

test('the page only listens: it has no way to send anything to the radio', () => {
    const dir = new URL('../../js/gauges-page/', import.meta.url);
    for (const file of readdirSync(dir)) {
        const code = readFileSync(new URL(file, dir), 'utf8');
        assert.doesNotMatch(code, /\bfetch\(|\/api\/|\.invoke\(|\.send\(|sendBeacon|XMLHttpRequest|WebSocket/, file);
    }
});
