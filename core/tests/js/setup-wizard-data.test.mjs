// node --test tests/js/setup-wizard-data.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { STEPS, nextStep, canAdvance, orderPorts, suggestedPort, suggestedBaud, labelOf } from '../../js/setup/setup-wizard-data.js';

test('the steps run radio, port, baud, test, band plan, done', () => {
    assert.deepEqual(STEPS, ['radio', 'port', 'baud', 'test', 'band', 'done']);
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
