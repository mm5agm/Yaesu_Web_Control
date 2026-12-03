// node --test tests/js/callsign-data.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { normaliseCall, bearingDeg, compassPoint, whereIs, errorWords, addRecent } from '../../js/callsign/callsign-data.js';

test('callsigns are checked and tidied', () => {
    assert.equal(normaliseCall(' mm5agm '), 'MM5AGM');
    assert.equal(normaliseCall('ea8/g4abc'), 'EA8/G4ABC');
    assert.equal(normaliseCall('HELLO'), '');
    assert.equal(normaliseCall('12345'), '');
    assert.equal(normaliseCall('G4ABC/'), '');
    assert.equal(normaliseCall('<b>'), '');
    assert.equal(normaliseCall(null), '');
});

test('beam headings', () => {
    // London to New York is the textbook 288 degrees.
    const lon = [51.5, -0.12], gla = [55.86, -4.25], nyc = [40.71, -74.0];
    assert.equal(bearingDeg(lon, nyc), 288);
    assert.equal(bearingDeg(nyc, lon), 51);
    assert.equal(bearingDeg([0, 0], [10, 0]), 0);
    assert.equal(bearingDeg([0, 0], [0, 10]), 90);
    assert.equal(bearingDeg(null, nyc), null);
    assert.equal(bearingDeg(gla, gla), null);
    assert.equal(compassPoint(0), 'N');
    assert.equal(compassPoint(47), 'NE');
    assert.equal(compassPoint(289), 'W');
    assert.equal(compassPoint(350), 'N');
    assert.equal(compassPoint(null), '');
});

test('where a station is: callbook grid beats the country centre', () => {
    const fromCall = whereIs('JA1ABC', 'IO75');
    assert.equal(fromCall.country, 'Japan');
    assert.equal(fromCall.exact, false);
    assert.ok(fromCall.km > 8000 && fromCall.km < 10000, String(fromCall.km));
    assert.equal(fromCall.longBeam, (fromCall.beam + 180) % 360);

    const withGrid = whereIs('W1AW', 'IO75', { grid: 'FN31pr', country: 'United States' });
    assert.equal(withGrid.exact, true);
    assert.ok(withGrid.km > 4800 && withGrid.km < 5200, String(withGrid.km));

    const withLatLon = whereIs('OK2CQR', 'IO75', { lat: 50.07, lon: 14.42, grid: '' });
    assert.equal(withLatLon.exact, true);

    const noHome = whereIs('G4ABC', '');
    assert.equal(noHome.country, 'England');
    assert.equal(noHome.km, null);
    assert.equal(noHome.beam, null);

    assert.equal(whereIs('Q9ZZ', 'IO75').country, '');
});

test('error words and recent list', () => {
    assert.match(errorWords('not-found'), /no entry/);
    assert.match(errorWords('login-failed', 'Wrong user name or password'), /Wrong user name/);
    assert.match(errorWords('offline'), /online/);
    assert.deepEqual(addRecent(['G4ABC', 'W1AW'], 'w1aw'), ['W1AW', 'G4ABC']);
    assert.deepEqual(addRecent(['G4ABC'], 'nope'), ['G4ABC']);
    assert.equal(addRecent(Array.from({ length: 12 }, (_, i) => `G${i}ABC`), 'MM5AGM').length, 10);
    assert.deepEqual(addRecent(null, 'mm5agm'), ['MM5AGM']);
});
