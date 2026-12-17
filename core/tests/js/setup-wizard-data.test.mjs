// node --test tests/js/setup-wizard-data.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { STEPS, nextStep, canAdvance, orderPorts, suggestedPort, suggestedBaud, labelOf,
    BASE_STEPS, buildSteps, extraOf, cleanCallsign, cleanGrid, cleanSwrLimit } from '../../js/setup/setup-wizard-data.js';

test('the steps run radio, port, baud, test, band plan, done', () => {
    assert.deepEqual(STEPS, ['radio', 'port', 'baud', 'test', 'band', 'swr', 'done']);
    assert.equal(nextStep('radio'), 'port');
    assert.equal(nextStep('test'), 'band');
    assert.equal(nextStep('port', -1), 'radio');
    assert.equal(nextStep('radio', -1), 'radio');
    assert.equal(nextStep('done'), 'done');
    assert.equal(nextStep('nonsense'), 'radio');
});

test('Next needs a choice on the steps that ask for one', () => {
    assert.equal(canAdvance('radio', {}), false);
    assert.equal(canAdvance('radio', { radioModel: 'FTdx10' }), true);
    assert.equal(canAdvance('port', { serialPort: '' }), false);
    assert.equal(canAdvance('port', { serialPort: 'COM5' }), true);
    assert.equal(canAdvance('baud', { baudRate: 0 }), false);
    assert.equal(canAdvance('baud', { baudRate: '38400' }), true);
    assert.equal(canAdvance('band', { bandPlan: 'Region1' }), true);
    assert.equal(canAdvance('test', {}), true);
});

test('the SWR limit is 1.5 to 5, to one decimal, and only needed when the stop is on', () => {
    assert.equal(cleanSwrLimit('3'), 3);
    assert.equal(cleanSwrLimit('2,56'), 2.6);
    assert.equal(cleanSwrLimit('1.4'), 0);
    assert.equal(cleanSwrLimit('6'), 0);
    assert.equal(cleanSwrLimit(''), 0);
    assert.equal(canAdvance('swr', { swrStopEnabled: true, swrStopLimit: '' }), false);
    assert.equal(canAdvance('swr', { swrStopEnabled: true, swrStopLimit: 3 }), true);
    assert.equal(canAdvance('swr', { swrStopEnabled: false, swrStopLimit: '' }), true);
});

const roles = { catRole: 'yaesu-cat', standardRole: 'yaesu-standard' };

test('the radio\'s CAT port comes first with a star; its other port says not for CAT', () => {
    const list = orderPorts(['COM10', 'COM3', 'COM9', 'COM4'], [
        { port: 'COM9', role: 'yaesu-standard', description: 'Silicon Labs Dual CP2105 USB to UART Bridge: Standard COM Port (COM9)' },
        { port: 'com10', role: 'yaesu-cat' },
        { port: 'COM3', description: 'Communications Port (COM3)' },
    ], roles);
    assert.deepEqual(list.map(p => p.port), ['COM10', 'COM3', 'COM4', 'COM9']);
    assert.equal(list[0].star, true);
    assert.equal(list[0].value, 'COM10', 'the radio buttons use value');
    assert.match(list[0].label, /^★ COM10/);
    assert.equal(list[1].label, 'COM3 — Communications Port');
    assert.equal(list[2].label, 'COM4');
    assert.match(list[3].label, /not for CAT/);
});

test('with no details (the Icom list) ports are just in number order', () => {
    const list = orderPorts(['COM12', 'COM2'], undefined, {});
    assert.deepEqual(list.map(p => [p.port, p.label, p.star]), [['COM2', 'COM2', false], ['COM12', 'COM12', false]]);
    assert.deepEqual(orderPorts(null), []);
});

test('the saved port is kept; otherwise only a single starred port is pre-selected', () => {
    const two = orderPorts(['COM5', 'COM7'], [{ port: 'COM5', role: 'yaesu-cat' }, { port: 'COM7', role: 'yaesu-cat' }], roles);
    assert.equal(suggestedPort(two), '');
    assert.equal(suggestedPort(two, 'com7'), 'COM7');
    const one = orderPorts(['COM5', 'COM7'], [{ port: 'COM7', role: 'yaesu-cat' }], roles);
    assert.equal(suggestedPort(one), 'COM7');
    assert.equal(suggestedPort(one, 'COM99'), 'COM7');
    assert.equal(suggestedPort(orderPorts(['COM1'])), '');
});

test('the baud rate follows the radio unless it is the saved one', () => {
    const baudFor = { 'FT-817': 4800, FTdx10: 38400 };
    assert.equal(suggestedBaud('FTdx10', { savedModel: 'FTdx10', savedBaud: 9600, baudFor }), 9600);
    assert.equal(suggestedBaud('FT-817', { savedModel: 'FTdx10', savedBaud: 9600, baudFor }), 4800);
    assert.equal(suggestedBaud('FT-991A', { savedModel: 'FTdx10', savedBaud: 9600, baudFor, fallback: 38400 }), 38400);
    assert.equal(suggestedBaud('X', {}), 0);
});

test('labelOf finds an option\'s label', () => {
    const opts = [{ value: 'Region1', label: 'IARU Region 1' }];
    assert.equal(labelOf(opts, 'Region1'), 'IARU Region 1');
    assert.equal(labelOf(opts, 'Japan'), 'Japan');
    assert.equal(labelOf(null, 4800), '4800');
});

const EXTRAS = [{ id: 'ft8', label: 'FT8' }, { id: 'spots', label: 'DX spots' }, { id: 'audio', label: 'Remote Audio' }];

test('with no extras offered the wizard is the plain steps', () => {
    assert.deepEqual(buildSteps([], ['spots']), STEPS);
    assert.deepEqual(buildSteps(undefined), STEPS);
});

test('with extras: About you and the tick boxes after the band plan, then a page per ticked feature in the app\'s order', () => {
    assert.deepEqual(buildSteps(EXTRAS, []), [...BASE_STEPS, 'done']);
    assert.deepEqual(BASE_STEPS.slice(-4), ['band', 'swr', 'you', 'extras']);
    const steps = buildSteps(EXTRAS, ['audio', 'ft8', 'nonsense']);
    assert.deepEqual(steps.slice(-4), ['extras', 'x:ft8', 'x:audio', 'done']);
    assert.equal(nextStep('band', 1, steps), 'swr');
    assert.equal(nextStep('swr', 1, steps), 'you');
    assert.equal(nextStep('extras', 1, steps), 'x:ft8');
    assert.equal(nextStep('x:audio', 1, steps), 'done');
    assert.equal(nextStep('x:ft8', -1, steps), 'extras');
});

test('extraOf finds the feature a page belongs to', () => {
    assert.equal(extraOf('x:spots', EXTRAS).label, 'DX spots');
    assert.equal(extraOf('spots', EXTRAS), null);
    assert.equal(extraOf('x:gone', EXTRAS), null);
    assert.equal(extraOf(undefined, EXTRAS), null);
});

test('callsigns are tidied and checked the Spot Map\'s way', () => {
    assert.equal(cleanCallsign(' mm5agm '), 'MM5AGM');
    assert.equal(cleanCallsign('ea8/g4abc/p'), 'EA8/G4ABC/P');
    assert.equal(cleanCallsign('G 4ABC'), 'G4ABC');
    assert.equal(cleanCallsign('ABCDEF'), '');
    assert.equal(cleanCallsign('12'), '');
    assert.equal(cleanCallsign('G4<b>'), '');
});

test('grid squares are 4 or 6 characters, stored upper case', () => {
    assert.equal(cleanGrid('io85'), 'IO85');
    assert.equal(cleanGrid('IO85cx'), 'IO85CX');
    assert.equal(cleanGrid('IO8'), '');
    assert.equal(cleanGrid('ZZ85'), '');
    assert.equal(cleanGrid('IO85zz'), '');
});

test('About you can be left empty, but not half right', () => {
    assert.equal(canAdvance('you', {}), true);
    assert.equal(canAdvance('you', { callsign: 'G4ABC', grid: 'IO85' }), true);
    assert.equal(canAdvance('you', { callsign: 'nonsense!' }), false);
    assert.equal(canAdvance('you', { grid: 'IO8' }), false);
});

test('every name the page imports from the data module is exported', async () => {
    const { readFileSync } = await import('node:fs');
    const page = readFileSync(new URL('../../js/setup/setup-wizard-page.js', import.meta.url), 'utf8');
    const m = page.match(/import\s*\{([^}]*)\}\s*from\s*'\.\/setup-wizard-data\.js'/);
    assert.ok(m, 'page imports the data module');
    const data = await import('../../js/setup/setup-wizard-data.js');
    for (const name of m[1].split(',').map(s => s.trim()).filter(Boolean)) {
        assert.ok(name in data, `setup-wizard-data.js exports ${name}`);
    }
});
