// The Radio-S view's sliders (core/js/radio-panel/slider.js).
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { panelSlider, stepValue, dragValue, SETTLE_MS, STOP_MS } from '../../js/radio-panel/slider.js';

test('a step lands on a whole step and stops at the ends', () => {
    assert.equal(stepValue(93, 1, 5, 0, 255), 100);
    assert.equal(stepValue(90, -1, 5, 0, 255), 85);
    assert.equal(stepValue(254, 1, 5, 0, 255), 255);
    assert.equal(stepValue(0, -10, 5, 0, 255), 0);
});

test('a drag moves from where the handle is, and catches at the centre', () => {
    const d = { min: 0, max: 100, step: 1 };
    assert.equal(dragValue(d, 0.5, 0), 50);
    assert.equal(dragValue(d, 0.5, 0.1), 60);
    assert.equal(dragValue(d, 0.5, 9), 100);
    const c = { min: -1000, max: 1000, step: 10, mid: 0 };
    assert.equal(dragValue(c, 0.5, 0.015), 0);
    assert.equal(dragValue(c, 0.5, 0.05), 100);
    assert.equal(dragValue({ ...c, stop: true }, 0.4, 0.14), 0);
});

// Just enough of a page to build one on.
class El {
    constructor() { this.style = {}; this.attrs = {}; this.on = {}; this.kids = []; this.cls = new Set(); this.classList = {
        toggle: (c, x) => (x ? this.cls.add(c) : this.cls.delete(c)), add: c => this.cls.add(c), remove: c => this.cls.delete(c) }; }
    set className(c) { this.cls = new Set(c.split(' ')); }
    append(...k) { this.kids.push(...k); }
    setAttribute(k, x) { this.attrs[k] = String(x); }
    addEventListener(t, f) { this.on[t] = f; }
    getBoundingClientRect() { return { width: 100 }; }
    find(c) { return this.cls.has(c) ? this : this.kids.map(k => k.find(c)).find(Boolean); }
    fire(t, e = {}) { this.on[t]?.({ preventDefault() {}, button: 0, pointerId: 1, ...e }); }
}
function make(t, def) {
    globalThis.document = { createElement: () => new El() };
    t.mock.timers.enable({ apis: ['setTimeout', 'Date'] });
    const sent = [];
    const sl = panelSlider({ label: 'X', min: 0, max: 100, step: 1, fmt: x => x + '%', ...def }, x => sent.push(x));
    return { sl, sent, track: sl.el.find('rp-sl-track'), text: () => sl.el.find('rp-sl-val').textContent };
}

test('an unknown value is dimmed and cannot be moved', t => {
    const { sl, sent, track, text } = make(t);
    assert.ok(sl.el.cls.has('idle'));
    sl.el.fire('wheel', { deltaY: -1 });
    track.fire('pointerdown', { clientX: 10 }); track.fire('pointermove', { clientX: 60 });
    assert.deepEqual(sent, []);
    sl.set(40);
    assert.ok(!sl.el.cls.has('idle'));
    assert.equal(text(), '40%');
    assert.equal(track.attrs['aria-valuetext'], '40%');
});

test('pressing the track alone changes nothing; dragging does', t => {
    const { sl, sent, track } = make(t);
    sl.set(40);
    track.fire('pointerdown', { clientX: 90 }); track.fire('pointermove', { clientX: 90 }); track.fire('pointerup');
    assert.deepEqual(sent, []);
    track.fire('pointerdown', { clientX: 90 }); track.fire('pointermove', { clientX: 85 }); track.fire('pointerup');
    assert.deepEqual(sent, [35]);
});

test("the radio's older reports wait while a slider is held, and the last one shows after", t => {
    const { sl, track, text } = make(t);
    sl.set(40);
    track.fire('pointerdown', { clientX: 0 }); track.fire('pointermove', { clientX: 20 });
    sl.set(45);
    t.mock.timers.tick(SETTLE_MS * 3);
    assert.equal(text(), '60%');
    track.fire('pointermove', { clientX: 30 });
    track.fire('pointerup');
    sl.set(66);
    assert.equal(text(), '70%');
    t.mock.timers.tick(SETTLE_MS * 3);
    assert.equal(text(), '66%');
});

test('a stop slider halts at the centre until the wheel rests', t => {
    const { sl, sent } = make(t, { min: -255, max: 255, step: 5, mid: 0, stop: true });
    sl.set(-10);
    const up = () => sl.el.fire('wheel', { deltaY: -1 });
    up(); up(); up(); up();
    assert.deepEqual(sent, [-5, 0]);
    t.mock.timers.tick(STOP_MS);
    up();
    assert.deepEqual(sent, [-5, 0, 5]);
});

test('steps may go past the track, and a change of range redraws', t => {
    const { sl, sent, track } = make(t, { min: -1000, max: 1000, step: 10, mid: 0, lo: -9990, hi: 9990 });
    sl.set(1000);
    sl.el.fire('wheel', { deltaY: -1 });
    assert.deepEqual(sent, [1010]);
    sl.set(1010, { max: 2000 });
    assert.equal(track.attrs['aria-valuemax'], '9990');
});
