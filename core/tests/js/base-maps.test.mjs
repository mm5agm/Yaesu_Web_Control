import { test } from 'node:test';
import assert from 'node:assert/strict';
import { BASE_MAPS, COUNTRY_COLOURS, DEFAULT_MAP, baseMap, thumbUrl } from '../../js/spotmap/base-maps.js';
import { decodeRegions, decodeCountries, decodeLakes, borderLines } from '../../js/spotmap/map-overlays.js';
import { REGIONS } from '../../js/spotmap/region-data.js';
import { COUNTRIES, LAKES } from '../../js/spotmap/country-data.js';

const countries = decodeCountries(COUNTRIES);
const find = cc => countries.find(c => c.cc === cc);

test('every map has its own id, a credit and something to show', () => {
    assert.equal(new Set(BASE_MAPS.map(m => m.id)).size, BASE_MAPS.length);
    for (const m of BASE_MAPS) {
        assert.ok(m.name && m.credit, m.id);
        assert.ok(m.countries || m.tiles.length > 0, m.id);
        assert.ok(['dark', 'photo', 'light'].includes(m.tone), m.id);
    }
});

test('an unknown saved map falls back to the default', () => {
    assert.equal(baseMap('gone').id, DEFAULT_MAP);
    assert.equal(baseMap(undefined).id, DEFAULT_MAP);
});

test('the Maps box starts with the three most different maps, each with a picture', () => {
    assert.deepEqual(BASE_MAPS.slice(0, 3).map(m => m.id), ['countries', 'satellite', 'dark']);
    for (const m of BASE_MAPS) {
        if (m.countries) assert.equal(thumbUrl(m), '');
        else assert.match(thumbUrl(m), /\/MapServer\/tile\/0\/0\/0$/);
    }
});

test('every country has a colour, an outline and a place for its name', () => {
    assert.ok(countries.length > 200);
    for (const c of countries) {
        assert.ok(COUNTRY_COLOURS[c.colour - 1], c.name);
        assert.ok(c.rings.length > 0 && c.rings.every(r => r.every(([la, lo]) => Math.abs(la) <= 90 && Math.abs(lo) <= 180)), c.name);
        assert.ok(Math.abs(c.lat) <= 90 && Math.abs(c.lon) <= 180 && c.labelZoom >= 0, c.name);
    }
    assert.ok(decodeLakes(LAKES).length > 5);
});

test('neighbours differ in colour', () => {
    for (const [a, b] of [['US', 'CA'], ['US', 'MX'], ['FR', 'DE'], ['FR', 'ES'], ['GB', 'IE'], ['NO', 'SE'], ['CN', 'RU'], ['IN', 'PK']]) {
        assert.notEqual(find(a).colour, find(b).colour, `${a} ${b}`);
    }
});

test('Crimea is part of Ukraine on both maps', () => {
    const inside = (la, lo, r) => r.reduce((c, [a, b], i) => {
        const [d, e] = r.at(i - 1);
        return (a > la) !== (d > la) && lo < (e - b) * (la - a) / (d - a) + b ? !c : c;
    }, false);
    for (const at of [[45.2, 34.3], [44.6, 33.6]]) {
        assert.deepEqual(countries.filter(c => c.rings.some(r => inside(...at, r))).map(c => c.cc), ['UA']);
        assert.deepEqual(decodeRegions(REGIONS).filter(c => c.rings.some(r => inside(...at, r))), []);
    }
});

test('a country inside another is drawn after it', () => {
    assert.ok(countries.indexOf(find('LS')) > countries.indexOf(find('ZA')));
});

test('borderLines leaves out the cut at 180 degrees', () => {
    const ring = [[60, 170], [60, 180], [70, 180], [70, 170], [60, 170]];
    assert.deepEqual(borderLines(ring), [[[60, 170], [60, 180]], [[70, 180], [70, 170], [60, 170]]]);
    assert.deepEqual(borderLines([[0, 0], [0, 1], [1, 1], [0, 0]]), [[[0, 0], [0, 1], [1, 1], [0, 0]]]);
});
