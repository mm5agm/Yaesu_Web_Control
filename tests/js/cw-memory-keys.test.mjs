// M1 to M5 in the CW Send panel: what each key shows and hands to send().
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { FakeElement } from './fake-dom.mjs';
import { readyMemory, CwMemoryKeys } from '../../js/cw/cw-memory-keys.js';

function keys() {
    globalThis.document = { createElement: t => new FakeElement(t, null) };
    const sent = [];
    const host = new FakeElement('div', null);
    return { host, sent, k: new CwMemoryKeys(host, t => sent.push(t)) };
}
const press = b => { if (!b.disabled) for (const f of [b.listeners.click ?? []].flat()) f({}); };

test('{CALL} becomes the callsign, in either case and more than once', () => {
    assert.deepEqual(readyMemory('CQ DE {CALL} {call} K', 'aa9zzz'), { text: 'CQ DE AA9ZZZ AA9ZZZ K', problem: null });
});

test('{CALL} with no callsign set is not sent', () => {
    assert.match(readyMemory('CQ DE {CALL}', '').problem, /callsign/);
    assert.equal(readyMemory('TU 73', '').problem, null);
});

test('an empty memory is not sent', () => {
    assert.match(readyMemory('  ', 'AA9ZZZ').problem, /empty/);
    assert.match(readyMemory(undefined, 'AA9ZZZ').problem, /empty/);
});

test('five keys, off until the messages are read', () => {
    const { host, sent } = keys();
    assert.equal(host.children.length, 5);
    assert.ok(host.children.every(b => b.disabled));
    host.children.forEach(press);
    assert.deepEqual(sent, []);
});

test('a key shows its text and sends that text once', () => {
    const { host, sent, k } = keys();
    k.set(['CQ DE {CALL}', 'TU 73', '', 'UR 5NN'], 'AA9ZZZ');
    assert.equal(host.children[0].textContent, 'M1 CQ DE AA9ZZZ');
    assert.equal(host.children[0].title, 'Send M1: CQ DE AA9ZZZ');
    assert.deepEqual(host.children.map(b => b.disabled), [false, false, true, false, true]);
    press(host.children[0]);
    press(host.children[2]);
    assert.deepEqual(sent, ['CQ DE AA9ZZZ']);
});

test('load reads the messages, and a failed read keeps what was there', async () => {
    const { host, k } = keys();
    globalThis.fetch = async url => { assert.equal(url, '/api/cat/cw/memories'); return { ok: true, json: async () => ({ messages: ['TU 73'], callsign: '' }) }; };
    await k.load();
    assert.equal(host.children[0].textContent, 'M1 TU 73');
    globalThis.fetch = async () => { throw new Error('gone'); };
    await k.load();
    assert.equal(host.children[0].disabled, false);
});
