// The "receive only" warning while another radio is connected, and the note
// when the server refuses to transmit (core/js/ui/other-radios.js).
import test from 'node:test';
import assert from 'node:assert/strict';
import vm from 'node:vm';
import { readFileSync } from 'node:fs';

const source = readFileSync(new URL('../../js/ui/other-radios.js', import.meta.url), 'utf8');

class El {
    constructor(tag) { this.tag = tag; this.kids = []; this.style = {}; this.attrs = {}; this.on = {}; this.own = ''; }
    set textContent(t) { this.own = t; }
    get textContent() { return this.own + this.kids.map(k => k.textContent).join(' '); }
    setAttribute(k, v) { this.attrs[k] = v; }
    addEventListener(k, f) { this.on[k] = f; }
    append(...k) { for (const e of k) { e.parent = this; this.kids.push(e); } }
    remove() { if (this.parent) this.parent.kids = this.parent.kids.filter(k => k !== this); this.parent = null; }
    querySelector(tag) { return this.kids.find(k => k.tag === tag) ?? null; }
    focus() { }
}

function page() {
    const p = { others: [], reply: null, ticks: [] };
    const body = new El('body');
    const find = id => body.kids.find(k => k.id === id) ?? null;
    const json = (status, data, headers = {}) => ({
        ok: status < 400, status, headers: { get: n => headers[n] ?? null },
        json: async () => data, clone() { return this; },
    });
    const window = { fetch: async url => url === '/api/other-radios' ? json(200, { others: p.others }) : json(...p.reply) };
    const document = { hidden: false, body, createElement: t => new El(t), getElementById: find, addEventListener() { } };
    vm.runInNewContext(source, {
        window, document, fetch: (...a) => window.fetch(...a),
        setInterval: f => p.ticks.push(f), setTimeout() { },
    });
    p.window = window;
    p.box = () => find('otherRadios');
    p.note = () => find('txNotAllowed');
    p.settle = () => new Promise(r => setImmediate(r));
    p.look = async () => { p.ticks[0](); await p.settle(); };
    return p;
}

test('no warning with one radio', async () => {
    const p = page();
    await p.settle();
    assert.equal(p.box(), null);
});

test('names the other radio, warns about the aerials, and goes when it does', async () => {
    const p = page();
    p.others = ['IC-7300MK2 in Icom Web Control'];
    await p.look();
    assert.match(p.box().textContent, /RECEIVE ONLY/);
    assert.match(p.box().textContent, /IC-7300MK2 in Icom Web Control/);
    assert.match(p.box().textContent, /can destroy the receiver/);
    p.others = [];
    await p.look();
    assert.equal(p.box(), null);
});

test('made small it still says receive only, and a further radio brings it back in full', async () => {
    const p = page();
    p.others = ['A'];
    await p.look();
    p.box().querySelector('button').on.click();
    assert.match(p.box().textContent, /Receive only: also connected: A/);
    assert.doesNotMatch(p.box().textContent, /WARNING/);
    await p.look();
    assert.doesNotMatch(p.box().textContent, /WARNING/);
    p.others = ['A', 'B'];
    await p.look();
    assert.match(p.box().textContent, /WARNING/);
});

test('says why transmit was refused, whichever button asked', async () => {
    const p = page();
    p.reply = [409, { error: 'Not transmitting: because.' }, { 'X-Tx-Refused': '1' }];
    const r = await p.window.fetch('/api/cat/tx', { method: 'POST' });
    await p.settle();
    assert.equal(r.status, 409);
    assert.equal(p.note().textContent, 'Not transmitting: because.');
});

test('other refusals are left to the page', async () => {
    const p = page();
    p.reply = [409, { error: 'Something else.' }];
    await p.window.fetch('/api/x');
    await p.settle();
    assert.equal(p.note(), null);
});
