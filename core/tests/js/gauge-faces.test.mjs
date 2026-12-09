// gauge.js + gauge-faces.js: the shared gauge classes keep the Yaesu faces,
// and IWC's <html data-gauge-faces="icom"> gives back exactly the faces IWC
// drew before the two apps shared one gauge.js.
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { GAUGE_FACES, faceOptions, pageFaces } from '../../js/guages/gauge-faces.js';

const origLog = console.log;
console.log = () => {};          // PowerGauge logs from its constructor
const { PowerGauge, ALCGauge, IDDGauge, VDDGauge, SMeterGauge, SWRGauge, TempGauge, CompressionGauge }
    = await import('../../js/guages/gauge.js');
console.log = origLog;

// What gaugeFactory.createGauge does, minus high contrast (off here).
const make = (Ctor, type, faces, options = {}) => {
    const saved = console.log; console.log = () => {};
    try { return new Ctor('c', Object.assign({}, faceOptions(type, faces), options)).config; }
    finally { console.log = saved; }
};

test('no face set: the Yaesu faces, power scaled to maxValue', () => {
    assert.deepEqual(make(PowerGauge, 'power', '').majorTicks,
        ['0', '25', '50', '75', '100', '125', '150', '175', '200']);
    const p100 = make(PowerGauge, 'power', '', { maxValue: 100 });
    assert.equal(p100.maxValue, 100);
    assert.equal(p100.highlights.at(-1).from, 87.5);
    assert.equal(make(ALCGauge, 'alc', '').maxValue, 255);
    assert.equal(make(CompressionGauge, 'compression', '').maxValue, 20);
    assert.equal(make(IDDGauge, 'idd', '').maxValue, 25);
    const vdd = make(VDDGauge, 'vdd', '');
    assert.deepEqual([vdd.minValue, vdd.maxValue, vdd.value], [40, 55, 50]);
});

test('icom faces match what IWC drew before', () => {
    const power = make(PowerGauge, 'power', 'icom');
    assert.equal(power.maxValue, 100);
    assert.deepEqual(power.majorTicks, ['0', '25', '50', '75', '100']);
    assert.deepEqual(power.labels, ['0', '25', '50', '75', '100']);
    assert.deepEqual(power.highlights.map(h => [h.from, h.to]), [[0, 90], [90, 100]]);

    const alc = make(ALCGauge, 'alc', 'icom');
    assert.equal(alc.maxValue, 100);
    assert.deepEqual(alc.labels, ['0', '20', '40', '60', '80', '100']);
    assert.deepEqual([alc.gaugeTitleDefault, alc.gaugeTitleSuffix], ['0', '%']);

    const comp = make(CompressionGauge, 'compression', 'icom');
    assert.equal(comp.maxValue, 30);
    assert.deepEqual(comp.majorTicks, ['0', '5', '10', '15', '20', '25', '30']);
    assert.deepEqual(comp.highlights.map(h => [h.from, h.to]), [[0, 10], [10, 20], [20, 30]]);
    assert.equal(make(IDDGauge, 'idd', 'icom').maxValue, 25, 'IDD is the same in both apps');

    const vdd = make(VDDGauge, 'vdd', 'icom');
    assert.deepEqual([vdd.minValue, vdd.maxValue, vdd.value, vdd.gaugeTitleDefault], [10, 16, 13.8, '13.8']);
    assert.deepEqual(vdd.majorTicks, ['10', '11', '12', '13', '14', '15', '16']);
    assert.deepEqual(vdd.highlights.map(h => [h.from, h.to]), [[10, 12.5], [12.5, 15], [15, 16]]);
    assert.equal(vdd.nominal, undefined, 'nominal is used, not passed to the gauge library');
});

test('caller options win over the face', () => {
    const power = make(PowerGauge, 'power', 'icom', { maxValue: 50, majorTicks: ['0', '50'] });
    assert.equal(power.maxValue, 50);
    assert.deepEqual(power.majorTicks, ['0', '50']);
});

test('types with no face, and unknown face sets, are left alone', () => {
    for (const type of ['smeter', 'swr', 'idd', 'temp', 'powerLinear', 'toString'])
        assert.deepEqual(faceOptions(type, 'icom'), {}, type);
    for (const faces of ['', 'yaesu', 'constructor', '__proto__', undefined])
        assert.deepEqual(faceOptions('power', faces), {}, String(faces));
});

test('faceOptions hands out copies, never the shared table', () => {
    const a = faceOptions('power', 'icom');
    a.highlights.push({ from: 1, to: 2 });
    a.majorTicks[0] = 'x';
    assert.equal(GAUGE_FACES.icom.power.highlights.length, 2);
    assert.equal(faceOptions('power', 'icom').majorTicks[0], '0');
});

test('pageFaces reads <html data-gauge-faces>', () => {
    assert.equal(pageFaces({ documentElement: { dataset: { gaugeFaces: 'icom' } } }), 'icom');
    assert.equal(pageFaces({ documentElement: { dataset: {} } }), '');
    assert.equal(pageFaces(undefined), '');
});

test('no gauge animates its needle (Firefox smear, IWC issue #2)', () => {
    for (const [Ctor, type] of [[SMeterGauge, 'smeter'], [PowerGauge, 'power'], [SWRGauge, 'swr'],
        [ALCGauge, 'alc'], [TempGauge, 'temp'], [CompressionGauge, 'compression'],
        [IDDGauge, 'idd'], [VDDGauge, 'vdd']]) {
        const cfg = make(Ctor, type, '');
        assert.equal(cfg.animation, false, type);
        assert.equal(cfg.animationDuration, undefined, type);
    }
});
