// node --test tests/js/spot-data.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';
import {
    gridToLatLon, distanceKm, bandOf, bandRank, topicCall, topicsFor, isCallsign,
    KINDS, classifyMqtt, fromReceptionReport, SpotStore, listRows, utcHhmm, formatDistance,
    bestDx, utcHhmmss, subsolarPoint, nightPolygon, countryFor, spotLatLon,
    STATES, spotState, greatCirclePath, longPathKm, EARTH_ROUND_KM,
    newestSecs, dotScale, fromRbn, rbnHeardText, rbnStations, rbnStationsText, roughPlace,
} from '../../js/spotmap/spot-data.js';

const near = (a, b, tol) => assert.ok(Math.abs(a - b) <= tol, `${a} not within ${tol} of ${b}`);

test('grid squares: 4 and 6 characters to the square centre', () => {
    const [lat4, lon4] = gridToLatLon('IO85');
    near(lat4, 55.5, 1e-9);
    near(lon4, -3, 1e-9);
    const [lat6, lon6] = gridToLatLon('io85cx');   // lower case is fine
    near(lat6, 55.979, 0.01);
    near(lon6, -3.792, 0.01);
    const [latF, lonF] = gridToLatLon('FN42');
    near(latF, 42.5, 1e-9);
    near(lonF, -71, 1e-9);
});

test('grid squares: rubbish gives null', () => {
    for (const g of ['', null, undefined, 'IO8', 'ZZ99', '1234', 'IOAB']) assert.equal(gridToLatLon(g), null, String(g));
    // A bad 3rd pair falls back to the 4-character centre.
    assert.deepEqual(gridToLatLon('IO85zz'), gridToLatLon('IO85'));
});

test('distance: Edinburgh area to Boston is about 5,000 km', () => {
    const km = distanceKm(gridToLatLon('IO85'), gridToLatLon('FN42'));
    near(km, 5070, 150);
    assert.equal(distanceKm(null, [0, 0]), null);
    assert.equal(distanceKm([10, 10], [10, 10]), 0);
});

test('bands from Hz', () => {
    assert.equal(bandOf(14_074_000), '20m');
    assert.equal(bandOf(7_074_000), '40m');
    assert.equal(bandOf(50_313_000), '6m');
    assert.equal(bandOf(5_357_000), '60m');
    assert.equal(bandOf(144_174_000), '2m');
    assert.equal(bandOf(0), '');
    assert.equal(bandOf(undefined), '');
    assert.equal(bandOf(13_000_000), '13.000 MHz');
    assert.ok(bandRank('160m') < bandRank('20m'));
    assert.ok(bandRank('20m') < bandRank('2m'));
    assert.ok(bandRank('13.000 MHz') > bandRank('70cm'));
});

test('topics: slash becomes a dot, both ends subscribed', () => {
    assert.equal(topicCall('mm5agm/p'), 'MM5AGM.P');
    assert.deepEqual(topicsFor('MM5AGM'), ['pskr/filter/v2/+/+/MM5AGM/#', 'pskr/filter/v2/+/+/+/MM5AGM/#']);
});

test('callsign check', () => {
    assert.ok(isCallsign('MM5AGM'));
    assert.ok(isCallsign('ea8/mm5agm'));
    assert.ok(!isCallsign('MM'));
    assert.ok(!isCallsign('MM5 AGM'));
    assert.ok(!isCallsign(''));
});

test('classify MQTT messages by which end the operator is', () => {
    const m = { sc: 'mm5agm', rc: 'K1ABC', t: 100, t_tx: 95 };
    assert.deepEqual(classifyMqtt(m, 'MM5AGM'), { kind: 'heardMe', raw: { ...m, t: 95 } });
    assert.equal(classifyMqtt({ sc: 'K1ABC', rc: 'MM5AGM', t: 5 }, 'MM5AGM').kind, 'iHeard');
    assert.equal(classifyMqtt({ sc: 'K1ABC', rc: 'G4XYZ' }, 'MM5AGM'), null);
    assert.equal(classifyMqtt(null, 'MM5AGM'), null);
});

test('query API reports map to MQTT field names', () => {
    const r = fromReceptionReport({
        senderCallsign: 'MM5AGM', senderLocator: 'IO85cx', receiverCallsign: 'K1ABC', receiverLocator: 'FN42',
        flowStartSeconds: '1700000000', frequency: '14075123', mode: 'FT8', sNR: '-12',
    });
    assert.deepEqual(r, { sc: 'MM5AGM', sl: 'IO85cx', rc: 'K1ABC', rl: 'FN42', t: '1700000000', f: '14075123', md: 'FT8', rp: '-12' });
});

test('store keeps the latest spot per station and drops repeats', () => {
    const st = new SpotStore();
    const a = st.add('heardMe', { sq: 1, sc: 'MM5AGM', sl: 'IO85cx', rc: 'K1ABC', rl: 'FN42', t: 100, f: 14074000, md: 'FT8', rp: -10 });
    assert.equal(a.call, 'K1ABC');
    assert.equal(a.band, '20m');
    assert.equal(a.snr, -10);
    assert.equal(st.gridFromSpots, 'IO85CX');
    assert.equal(st.add('heardMe', { sq: 1, sc: 'MM5AGM', rc: 'K1ABC', rl: 'FN42', t: 100 }), null, 'same sq');
    assert.equal(st.add('heardMe', { sc: 'MM5AGM', rc: 'K1ABC', rl: 'FN42', t: 50, rp: 3 }), null, 'older');
    st.add('heardMe', { sc: 'MM5AGM', rc: 'K1ABC', rl: 'FN42', t: 200, f: 7074000, rp: '' });
    const held = st.byKind.heardMe.get('K1ABC');
    assert.equal(held.t, 200);
    assert.equal(held.band, '40m');
    assert.equal(held.snr, null, 'empty SNR is null, not 0');
    assert.equal(st.add('iHeard', { sc: 'W1AW', sl: '', rc: 'MM5AGM', t: 300 }), null, 'no grid');
    assert.equal(st.add('nonsense', { sc: 'W1AW' }), null);
});

test('store: within() honours the window and the kinds', () => {
    const st = new SpotStore();
    st.add('heardMe', { sc: 'MM5AGM', rc: 'K1ABC', rl: 'FN42', t: 1000 });
    st.add('iHeard', { sc: 'W1AW', sl: 'FN31', rc: 'MM5AGM', t: 1500 });
    assert.equal(st.within(1600, 600).length, 2);
    assert.equal(st.within(1600, 300).length, 1);
    assert.equal(st.within(1600, 600, ['iHeard'])[0].call, 'W1AW');
    st.clear();
    assert.equal(st.within(1600, 9999).length, 0);
});

test('band counts: stations per band both ways, a station on two bands counts on both', () => {
    const st = new SpotStore();
    const me = 'MM5AGM';
    st.add('heardMe', { sc: me, rc: 'K1ABC', rl: 'FN42', t: 100, f: 14074000 });
    st.add('heardMe', { sc: me, rc: 'K1ABC', rl: 'FN42', t: 200, f: 7074000 });   // moved to 40m
    st.add('heardMe', { sc: me, rc: 'K1ABC', rl: 'FN42', t: 150, f: 14075000 });  // older 20m spot still updates 20m
    st.add('heardMe', { sc: me, rc: 'W1AW', rl: 'FN31', t: 210, f: 14074000 });
    st.add('iHeard', { sc: 'JA1XYZ', sl: 'PM95', rc: me, t: 220, f: 14074000 });
    st.add('iHeard', { sc: 'VK2RT', sl: 'QF56', rc: me, t: 230, f: 3573000 });
    st.add('iHeard', { sc: 'G4OLD', sl: 'IO91', rc: me, t: 10, f: 28074000 });     // outside the window
    st.add('iHeard', { sc: 'NOFREQ', sl: 'IO91', rc: me, t: 230 });                // no band: not counted
    const rows = st.bandCounts(250, 200);
    assert.deepEqual(rows, [
        { band: '80m', heardMe: 0, iHeard: 1 },
        { band: '40m', heardMe: 1, iHeard: 0 },
        { band: '20m', heardMe: 2, iHeard: 1 },
    ]);
    assert.equal(st.byBand.heardMe.get('K1ABC|20m').t, 150);
    assert.equal(st.byKind.heardMe.get('K1ABC').band, '40m', 'the map still shows the latest spot');
    // Picking a band lists everyone heard there, even if they have moved on.
    assert.deepEqual(st.within(250, 200, ['heardMe'], '20m').map(s => s.call).sort(), ['K1ABC', 'W1AW']);
    assert.deepEqual(st.within(250, 200, ['heardMe']).map(s => s.call).sort(), ['K1ABC', 'W1AW']);
    assert.deepEqual(st.within(250, 1000, KINDS, '10m').map(s => s.call), ['G4OLD']);
    st.clear();
    assert.deepEqual(st.bandCounts(250, 200), []);
});

test('band counts: out-of-band frequencies sort after the bands, by frequency', () => {
    const st = new SpotStore();
    st.add('iHeard', { sc: 'A1A', sl: 'IO91', rc: 'MM5AGM', t: 1, f: 4625000 });
    st.add('iHeard', { sc: 'B1B', sl: 'IO91', rc: 'MM5AGM', t: 1, f: 474200 });
    st.add('iHeard', { sc: 'C1C', sl: 'IO91', rc: 'MM5AGM', t: 1, f: 14074000 });
    assert.deepEqual(st.bandCounts(2, 10).map(r => r.band), ['20m', '0.474 MHz', '4.625 MHz']);
});

test('list rows: distance filled in and every sort order', () => {
    const home = gridToLatLon('IO85');
    const spots = [
        { kind: 'heardMe', call: 'K1ABC', grid: 'FN42', t: 100, band: '20m', snr: -10 },
        { kind: 'iHeard', call: 'DL1XX', grid: 'JO62', t: 300, band: '40m', snr: 5 },
        { kind: 'heardMe', call: 'VK2RT', grid: 'QF56', t: 200, band: '20m', snr: null },
    ];
    assert.deepEqual(listRows(spots, home).map(r => r.call), ['DL1XX', 'VK2RT', 'K1ABC']);
    assert.deepEqual(listRows(spots, home, 'time', false).map(r => r.call), ['K1ABC', 'VK2RT', 'DL1XX']);
    assert.deepEqual(listRows(spots, home, 'distance').map(r => r.call), ['VK2RT', 'K1ABC', 'DL1XX']);
    assert.deepEqual(listRows(spots, home, 'snr').map(r => r.call), ['DL1XX', 'K1ABC', 'VK2RT']);
    assert.deepEqual(listRows(spots, home, 'call', false).map(r => r.call), ['DL1XX', 'K1ABC', 'VK2RT']);
    assert.deepEqual(listRows(spots, home, 'band', false).map(r => r.call), ['DL1XX', 'K1ABC', 'VK2RT']);
    assert.ok(listRows(spots, home)[0].km > 1000);
    assert.equal(listRows(spots, null)[0].km, null, 'no home, no distance');
});

test('time and distance formatting', () => {
    assert.equal(utcHhmm(0), '00:00');
    assert.equal(utcHhmm(1700000000), '22:13');
    assert.equal(formatDistance(5070.4), '5,070 km');
    assert.equal(formatDistance(1609.344, true), '1,000 mi');
    assert.equal(formatDistance(null), '');
});

test('best DX: the furthest station each way, in the spots given', () => {
    const home = gridToLatLon('IO85');
    const spots = [
        { kind: 'heardMe', call: 'W1AW', grid: 'FN31', t: 100, band: '20m' },
        { kind: 'heardMe', call: 'VK2XX', grid: 'QF56', t: 90, band: '20m' },
        { kind: 'iHeard', call: 'DL1AA', grid: 'JO62', t: 80, band: '40m' },
        { kind: 'iHeard', call: 'JA1AA', grid: 'PM95', t: 70, band: '20m' },
    ];
    const best = bestDx(spots, home);
    assert.equal(best.heardMe.call, 'VK2XX');
    assert.ok(best.heardMe.km > 16000);
    assert.equal(best.iHeard.call, 'JA1AA');
    assert.deepEqual(bestDx([], home), { heardMe: null, iHeard: null });
    // No home grid yet: no distances, so no best DX.
    assert.deepEqual(bestDx(spots, null), { heardMe: null, iHeard: null });
});

test('clock: seconds to HH:MM:SS UTC', () => {
    assert.equal(utcHhmmss(Date.UTC(2026, 10, 28, 9, 5, 7) / 1000), '09:05:07');
});

test('sun: overhead point at a solstice, an equinox and noon at Greenwich', () => {
    // June solstice 2026-06-21 08:24 UTC: sun over the Tropic of Cancer.
    near(subsolarPoint(Date.UTC(2026, 5, 21, 8, 24))[0], 23.44, 0.05);
    // March equinox 2026-03-20 14:46 UTC: sun over the equator.
    near(subsolarPoint(Date.UTC(2026, 2, 20, 14, 46))[0], 0, 0.05);
    // December solstice: Tropic of Capricorn.
    near(subsolarPoint(Date.UTC(2026, 11, 21, 20, 50))[0], -23.44, 0.05);
    // 12:00 UTC: the sun is near Greenwich, off by the equation of time (under 17 minutes, 4.3 degrees).
    for (const month of [0, 3, 6, 9, 10]) {
        const lon = subsolarPoint(Date.UTC(2026, month, 15, 12, 0))[1];
        assert.ok(Math.abs(lon) < 4.5, `month ${month}: ${lon}`);
    }
    // 2026-11-03 12:00 UTC: the equation of time is +16.4 min, so the sun has passed Greenwich and is 4.1 degrees west.
    near(subsolarPoint(Date.UTC(2026, 10, 3, 12, 0))[1], -4.1, 0.15);
});

test('grey line: every point is 90 degrees from the sun, closed round the dark pole', () => {
    for (const when of [Date.UTC(2026, 10, 28, 15, 0), Date.UTC(2026, 5, 21, 3, 0), Date.UTC(2026, 2, 20, 14, 46)]) {
        const sun = subsolarPoint(when);
        const poly = nightPolygon(when, 5);
        const line = poly.slice(0, -2);
        assert.equal(line.length, 73);
        assert.equal(line[0][1], -180);
        near(line.at(-1)[1], 180, 1e-9);
        for (const p of line) near(distanceKm(sun, p) / (6371 * Math.PI / 180), 90, 0.01);
        // The dark pole is the one away from the sun.
        assert.equal(poly.at(-1)[0], sun[0] > 0 ? -90 : 90);
    }
});

test('countryFor: callsign to country centre', () => {
    assert.equal(countryFor('JY4CH').name, 'Jordan');
    assert.equal(countryFor('MM5AGM').name, 'Scotland');
    assert.equal(countryFor('PC9K').name, 'Netherlands');
    assert.equal(countryFor('KH6XX').name, 'Hawaii');
    assert.equal(countryFor('UA0ABC').name, 'Asiatic Russia');
    const jy = countryFor('jy4ch');
    near(jy.lat, 31.18, 0.01);
    near(jy.lon, 36.42, 0.01);   // east positive, unlike cty.dat
});

test('countryFor: portable calls and rubbish', () => {
    assert.equal(countryFor('EA8/G4ABC').name, 'Canary Islands');
    assert.equal(countryFor('G4ABC/P').name, 'England');
    assert.equal(countryFor('<JY4CH>').name, 'Jordan');
    assert.equal(countryFor('G4ABC/MM'), null);
    assert.equal(countryFor(''), null);
    assert.equal(countryFor(null), null);
});

test('store: an approximate spot goes on, and a real grid replaces it', () => {
    const store = new SpotStore();
    const approx = store.add('iHeard', { sc: 'JY4CH', sl: '', rc: 'MM5AGM', t: 1000, f: 14075000, md: 'FT8', rp: -5, sq: 'a', ll: [31.18, 36.42], approx: 'Jordan' });
    assert.ok(approx);
    assert.equal(approx.grid, '');
    assert.equal(approx.approx, 'Jordan');
    assert.deepEqual(spotLatLon(approx), [31.18, 36.42]);
    assert.equal(store.gridFor('JY4CH'), '');   // an approximate spot is no grid
    // A real grid wins even when a little older.
    const real = store.add('iHeard', { sc: 'JY4CH', sl: 'KM71', rc: 'MM5AGM', t: 900, f: 14075000, md: 'FT8', rp: -5, sq: 'b' });
    assert.ok(real);
    assert.equal(store.byKind.iHeard.get('JY4CH').grid, 'KM71');
    assert.equal(store.gridFor('JY4CH'), 'KM71');
    // And a newer approximate spot doesn't push the real one off.
    assert.equal(store.add('iHeard', { sc: 'JY4CH', sl: '', rc: 'MM5AGM', t: 2000, f: 14075000, sq: 'c', ll: [31, 36], approx: 'Jordan' }), null);
    assert.equal(store.byKind.iHeard.get('JY4CH').grid, 'KM71');
});

test('store: no grid and no position is still turned away', () => {
    const store = new SpotStore();
    assert.equal(store.add('iHeard', { sc: 'JY4CH', sl: '', rc: 'MM5AGM', t: 1000 }), null);
});

test('best DX leaves out approximate spots', () => {
    const home = gridToLatLon('IO85');
    const spots = [
        { kind: 'iHeard', call: 'VK2X', grid: '', ll: [-23.7, 132.33], approx: 'Australia', t: 1, band: '20m', mode: 'FT8', snr: 0 },
        { kind: 'iHeard', call: 'JY4CH', grid: 'KM71', t: 1, band: '20m', mode: 'FT8', snr: 0 },
    ];
    assert.equal(bestDx(spots, home).iHeard.call, 'JY4CH');
    assert.ok(listRows(spots, home).find(r => r.call === 'VK2X').km > 10000);   // the list still shows a distance
});

test('state: what a decoded station was doing, for 2 minutes', () => {
    const store = new SpotStore();
    const s = store.add('iHeard', { sc: 'JY4CH', sl: 'KM71', rc: 'MM5AGM', t: 1000, f: 14075000, md: 'FT8', rp: -5, sq: 'ws1', st: 'qso', to: 'DL1ABC' });
    assert.equal(s.st, 'qso');
    assert.equal(s.to, 'DL1ABC');
    assert.equal(s.ws, true);
    assert.equal(spotState(s, 1060), 'qso');
    assert.equal(spotState(s, 1120), 'qso');
    assert.equal(spotState(s, 1121), '');
    assert.deepEqual(STATES, ['cq', 'you', 'qso', 'fin']);
});

test('state: only from the decodes, and only known states', () => {
    const store = new SpotStore();
    const mqtt = store.add('iHeard', { sc: 'K1ABC', sl: 'FN42', rc: 'MM5AGM', t: 1000, f: 14075000, md: 'FT8', rp: -5, sq: 'p1' });
    assert.equal(mqtt.ws, undefined);
    assert.equal(spotState(mqtt, 1000), '');
    const odd = store.add('iHeard', { sc: 'K2ABC', sl: 'FN31', rc: 'MM5AGM', t: 1000, f: 14075000, md: 'FT8', rp: -5, sq: 'ws2', st: 'tx' });
    assert.equal(spotState(odd, 1000), '');
    const heardMe = store.add('heardMe', { sc: 'MM5AGM', sl: 'IO85', rc: 'K3ABC', rl: 'FN20', t: 1000, f: 14075000, md: 'FT8', rp: -5, sq: 'p2', st: 'cq' });
    assert.equal(spotState(heardMe, 1000), '');
    assert.equal(spotState(null, 1000), '');
});

// Sum of the great-circle legs of a drawn path, in km.
const pathKm = pts => pts.slice(1).reduce((km, p, i) => km + distanceKm(pts[i], p), 0);
const lonStepsSmall = pts => pts.slice(1).every((p, i) => Math.abs(p[1] - pts[i][1]) < 30);

test('great circle: the short path is as long as the distance, and starts and ends at the stations', () => {
    const a = gridToLatLon('IO85'), b = gridToLatLon('FN42');
    const pts = greatCirclePath(a, b);
    assert.deepEqual(pts[0], a);
    near(pts.at(-1)[0], b[0], 1e-6);
    near(pts.at(-1)[1], b[1], 1e-6);
    near(pathKm(pts), distanceKm(a, b), 5);
    // Scotland to Boston goes north of the straight line on a map: over the Atlantic towards Greenland.
    assert.ok(Math.max(...pts.map(p => p[0])) > 55);
});

test('great circle: the long path goes the rest of the way round, the other way', () => {
    const a = gridToLatLon('IO85'), b = gridToLatLon('FN42');
    const pts = greatCirclePath(a, b, true);
    assert.deepEqual(pts[0], a);
    near(pts.at(-1)[0], b[0], 1e-6);
    near(Math.cos((pts.at(-1)[1] - b[1]) * Math.PI / 180), 1, 1e-9);
    near(pathKm(pts), EARTH_ROUND_KM - distanceKm(a, b), 5);
    near(longPathKm(a, b), EARTH_ROUND_KM - distanceKm(a, b), 1e-9);
    assert.equal(longPathKm(null, b), null);
    // Long path from Scotland to Boston heads east first, not west.
    assert.ok(pts[1][1] > a[1]);
    assert.ok(lonStepsSmall(pts));
});

test('great circle: across the Pacific the longitudes carry on past 180 instead of jumping back', () => {
    // Australia (QF56, Sydney) to the US West Coast (CM87): short path over the Pacific.
    const a = gridToLatLon('QF56'), b = gridToLatLon('CM87');
    const pts = greatCirclePath(a, b);
    assert.ok(lonStepsSmall(pts));
    assert.ok(pts.at(-1)[1] > 180, 'ends east of 180, not at -122');
    near(pts.at(-1)[1] - 360, b[1], 1e-6);
    near(pathKm(pts), distanceKm(a, b), 5);
    // The long path from Sydney to California goes west, over the Indian Ocean and Africa.
    const lp = greatCirclePath(a, b, true);
    assert.ok(lonStepsSmall(lp));
    assert.ok(lp[1][1] < a[1]);
    near(lp.at(-1)[1], b[1], 1e-6);
});

test('great circle: same point, opposite points and missing ends', () => {
    assert.equal(greatCirclePath(null, [0, 0]), null);
    assert.equal(greatCirclePath([0, 0], undefined), null);
    assert.deepEqual(greatCirclePath([10, 20], [10, 20]), [[10, 20], [10, 20]]);
    // Same place, long path: once right round.
    near(pathKm(greatCirclePath([10, 20], [10, 20], true)), EARTH_ROUND_KM, 5);
    // Exactly opposite: half way round either way, over a pole.
    const s = greatCirclePath([0, 0], [0, 180]), l = greatCirclePath([0, 0], [0, 180], true);
    near(pathKm(s), EARTH_ROUND_KM / 2, 5);
    near(pathKm(l), EARTH_ROUND_KM / 2, 5);
    near(Math.max(...s.map(p => p[0])), 90, 1.5);
    near(Math.min(...l.map(p => p[0])), -90, 1.5);
    for (const p of [...s, ...l]) assert.ok(Number.isFinite(p[0]) && Number.isFinite(p[1]));
});

test('great circle: step size sets how many points', () => {
    const a = [0, 0], b = [0, 90];
    assert.equal(greatCirclePath(a, b, false, 2).length, 46);
    assert.equal(greatCirclePath(a, b, false, 10).length, 10);
    assert.equal(greatCirclePath([0, 0], [0, 1], false, 2).length, 3);   // at least 2 legs
});

test('newest: own decodes count as new for 45 s, PSK Reporter spots for 3 minutes', () => {
    assert.equal(newestSecs('iHeard', true), 45);
    assert.equal(newestSecs('iHeard', false), 180);
    assert.equal(newestSecs('heardMe', true), 180);
});

test('dots are small on the whole world and full size zoomed in', () => {
    assert.equal(dotScale(1), 0.6);
    assert.ok(dotScale(3.5) > 0.6 && dotScale(3.5) < 1);
    assert.equal(dotScale(8), 1);
});

test('Reverse Beacon Network: a receiver that heard me goes on the map, and off again', () => {
    const s = new SpotStore();
    const i = { seq: 1, call: 'KM3T-2', grid: 'FN42ET', f: 14021000, md: 'CW', rp: 24, speed: 22, t: 1000 };
    const spot = s.add('heardMe', fromRbn(i, 'AA9ZZZ', 'IO85', 'a.1'));
    assert.deepEqual([spot.call, spot.grid, spot.band, spot.mode, spot.snr, spot.speed, spot.rbn],
        ['KM3T-2', 'FN42ET', '20m', 'CW', 24, '22 WPM', true]);
    assert.equal(s.add('heardMe', fromRbn(i, 'AA9ZZZ', 'IO85', 'a.1')), null);     // a repeat

    // No grid in the network's list: the middle of its country, marked as such.
    const far = s.add('heardMe', fromRbn({ ...i, seq: 2, call: 'G4ABC-1', grid: '', md: 'RTTY', speed: 45 }, 'AA9ZZZ', '', 'a.1'));
    assert.equal(far.approx, 'England');
    assert.equal(far.speed, '45 baud');

    s.add('heardMe', { rc: 'AA9YYY', rl: 'FN42', f: 14074000, t: 1000, sq: 5 });
    s.dropRbn();
    assert.deepEqual(s.within(1001, 60).map(x => x.call), ['AA9YYY']);
    assert.equal(s.bandCounts(1001, 60)[0].heardMe, 1);
    // Switched on again: the same report, read in a new pass, comes back.
    assert.ok(s.add('heardMe', fromRbn(i, 'AA9ZZZ', 'IO85', 'a.2')));
});

test('Reverse Beacon Network: the words in the top bar', () => {
    assert.equal(rbnHeardText({ enabled: false, status: 'off' }, 0), '');
    assert.equal(rbnHeardText({ enabled: true, status: 'connected' }, 0), 'RBN: connected \u00b7 no reports yet');
    assert.equal(rbnHeardText({ enabled: true, status: 'connected' }, 1), 'RBN: connected \u00b7 1 receiver heard you');
    assert.match(rbnHeardText({ enabled: true, status: 'disconnected', detail: 'No answer' }, 3), /not connected \(No answer\)/);
    assert.equal(rbnHeardText({ enabled: true, status: 'off', detail: 'No callsign set' }, 0), 'RBN: No callsign set');
});

test('RBN stations: the latest of each in the window, on the picked band', () => {
    const i = (call, f, t, more = {}) => ({ call, f, t, md: 'CW', rp: 12, speed: 25, by: 'KM3T-2', ...more });
    const items = [i('G4ABC', 14021000, 900), i('G4ABC', 7021000, 950), i('W6AAA', 14030000, 990, { md: 'RTTY', speed: 45, rp: null }),
        i('AA9ZZZ', 14022000, 999), i('DL1AAA', 14025000, 100), i('G4ABC/MM', 14026000, 999)];
    const opts = { nowSecs: 1000, windowSecs: 300, own: 'AA9ZZZ' };
    const all = rbnStations(items, opts);
    assert.deepEqual(all.map(s => [s.call, s.band, s.speed, s.snr]), [['G4ABC', '40m', '25 WPM', 12], ['W6AAA', '20m', '45 baud', null]]);
    assert.deepEqual(rbnStations(items, { ...opts, band: '20m' }).map(s => [s.call, s.hz]), [['G4ABC', 14021000], ['W6AAA', 14030000]]);
});

test('a rough place is steady, near its country or US area, and not all on one point', () => {
    assert.deepEqual(roughPlace('G4ABC'), roughPlace('G4ABC'));
    assert.notDeepEqual(roughPlace('G4ABC').ll, roughPlace('G4ABD').ll);
    const [la, lo] = roughPlace('K6XYZ').ll;
    assert.ok(Math.abs(la - 37) < 3 && Math.abs(lo + 120) < 4);
    assert.ok(roughPlace('W1AAA/6').ll[1] < -115);
    const spread = new Set(Array.from({ length: 50 }, (_, n) => roughPlace('DL1A' + String.fromCharCode(65 + n % 26) + (n > 25 ? 'A' : 'B')).ll.map(v => v.toFixed(2)).join()));
    assert.equal(spread.size, 50);
    assert.equal(roughPlace('G4ABC/MM'), null);
});

test('what the bar says about RBN stations', () => {
    assert.equal(rbnStationsText({ enabled: false }, 3), '');
    assert.equal(rbnStationsText({ enabled: true, status: 'connected', nearMiles: 0 }, 3), 'RBN stations: 3');
    assert.equal(rbnStationsText({ enabled: true, status: 'connected', continent: 'EU', wwaOnly: true, nearMiles: 100 }, 3), 'RBN stations: 3 (Europe, WWA only, heard within 100 miles)');
    assert.equal(rbnStationsText({ enabled: true, status: 'connecting' }, 0), 'RBN stations: connecting\u2026');
});
