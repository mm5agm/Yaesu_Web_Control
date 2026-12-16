// node --test tests/js/rotator-data.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { parseBearing, bearingAt, wrap, reciprocal, needleEnd, headingWords, statusWords } from '../../js/rotator/rotator-data.js';

test('typed bearings', () => {
    assert.equal(parseBearing('123'), 123);
    assert.equal(parseBearing(' 45° '), 45);
    assert.equal(parseBearing('0'), 0);
    assert.equal(parseBearing('360'), 0);
    assert.equal(parseBearing('ne'), 45);
    assert.equal(parseBearing('WSW'), 247);
    assert.equal(parseBearing('361'), null);
    assert.equal(parseBearing('-5'), null);
    assert.equal(parseBearing('12.5'), null);
    assert.equal(parseBearing(''), null);
    assert.equal(parseBearing(null), null);
});

test('wrapping and the long path', () => {
    assert.equal(wrap(-10), 350);
    assert.equal(wrap(725), 5);
    assert.equal(reciprocal(288), 108);
    assert.equal(reciprocal(90), 270);
});

test('needle ends: north is up, east is right', () => {
    assert.deepEqual(needleEnd(0, 10), { x: 0, y: -10 });
    assert.deepEqual(needleEnd(90, 10), { x: 10, y: 0 });
    assert.deepEqual(needleEnd(180, 10, 50, 50), { x: 50, y: 60 });
});

test('a click on the compass', () => {
    assert.equal(bearingAt(100, 20, 100, 100), 0);
    assert.equal(bearingAt(180, 100, 100, 100), 90);
    assert.equal(bearingAt(100, 180, 100, 100), 180);
    assert.equal(bearingAt(20, 100, 100, 100), 270);
    assert.equal(bearingAt(99.9, 20, 100, 100), 0); // 359.9 rounds to north, not 360
    assert.equal(bearingAt(105, 100, 100, 100, 12), null);
    assert.equal(bearingAt(100, 100, 100, 100), null);
    for (let d = 0; d < 360; d++) {
        const p = needleEnd(d, 80, 100, 100);
        assert.equal(bearingAt(p.x, p.y, 100, 100, 12), d);
    }
});

test('words', () => {
    assert.equal(headingWords(288), '288° W');
    assert.equal(headingWords(null), '');
    assert.match(statusWords({ port: '' }), /No rotator controller/);
    assert.match(statusWords({ port: 'COM5', error: 'COM5 is in use' }), /in use/);
    assert.match(statusWords({ port: 'COM5', heading: null }), /Waiting/);
    assert.equal(statusWords({ port: 'COM5', heading: 100, target: 315 }), 'Turning to 315° NW, now at 100° E.');
    assert.equal(statusWords({ port: 'COM5', heading: 45, target: null }), 'Pointing 45° NE.');
    assert.equal(statusWords(null), 'Could not reach the app.');
});
