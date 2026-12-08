import test, { mock } from 'node:test';
import assert from 'node:assert/strict';

class FakeWebSocket {
    static OPEN = 1;
    static all = [];
    readyState = 0;
    sent = [];
    constructor(url) { this.url = url; FakeWebSocket.all.push(this); }
    send(s) { this.sent.push(s); }
    close() { this.readyState = 3; this.onclose?.(); }
    open() { this.readyState = 1; this.onopen?.(); }
    drop() { this.readyState = 3; this.onclose?.(); }
}
const listeners = {};
globalThis.WebSocket = FakeWebSocket;
globalThis.location = { host: 'h:1', protocol: 'http:' };
globalThis.document = {
    hidden: false,
    addEventListener: (t, f) => { listeners[t] = f; },
    removeEventListener: (t, f) => { if (listeners[t] === f) delete listeners[t]; },
};
const { subscribeSpectrum, shown } = await import('../../wwwroot/js/sdr/spectrum-subscribe.js');

function setup(wanted) {
    FakeWebSocket.all.length = 0;
    mock.timers.enable({ apis: ['setInterval', 'setTimeout'] });
    const stop = subscribeSpectrum(null, wanted, () => {});
    return { stop, ws: () => FakeWebSocket.all.at(-1) };
}

test('sends the wanted streams on open and again only when they change', t => {
    let ids = ['A', 'B'];
    const { stop, ws } = setup(() => ids);
    ws().open();
    assert.deepEqual(ws().sent, ['AB']);
    mock.timers.tick(1000);
    assert.deepEqual(ws().sent, ['AB']);
    ids = ['B'];
    mock.timers.tick(250);
    assert.deepEqual(ws().sent, ['AB', 'B']);
    stop(); mock.timers.reset();
});

test('a hidden tab asks for nothing at once and for its streams again when shown', t => {
    let ids = ['A'];
    const { stop, ws } = setup(() => (document.hidden ? [] : ids));
    ws().open();
    document.hidden = true; listeners.visibilitychange();
    assert.deepEqual(ws().sent, ['A', '']);
    document.hidden = false; listeners.visibilitychange();
    assert.deepEqual(ws().sent, ['A', '', 'A']);
    stop(); mock.timers.reset();
});

test('after a drop it reconnects once a second later and asks again', t => {
    const { stop, ws } = setup(() => ['A', 'B']);
    const first = ws();
    first.open();
    first.drop();
    assert.equal(FakeWebSocket.all.length, 1);
    mock.timers.tick(1000);
    assert.equal(FakeWebSocket.all.length, 2);
    ws().open();
    assert.deepEqual(ws().sent, ['AB']);
    stop(); mock.timers.reset();
});

test('stopping closes the socket and no longer reconnects', t => {
    const { stop, ws } = setup(() => ['A']);
    ws().open();
    stop();
    assert.equal(ws().readyState, 3);
    mock.timers.tick(5000);
    assert.equal(FakeWebSocket.all.length, 1);
    assert.equal(listeners.visibilitychange, undefined);
    mock.timers.reset();
});

test('shown is false for a hidden tab and for an element with no layout', () => {
    const el = { getClientRects: () => [{}] };
    document.hidden = false;
    assert.equal(shown(el), true);
    assert.equal(shown({ getClientRects: () => [] }), false);
    assert.equal(shown(null), false);
    document.hidden = true;
    assert.equal(shown(el), false);
    document.hidden = false;
});

test('a socket that never opens backs off, then SignalR takes over until the socket opens', t => {
    FakeWebSocket.all.length = 0;
    mock.timers.enable({ apis: ['setInterval', 'setTimeout'] });
    const invoked = [];
    const conn = { state: 'Connected', connectionId: 'c1', invoke: (name, ids) => { invoked.push([name, ids]); return Promise.resolve(); } };
    const stop = subscribeSpectrum(conn, () => ['A'], () => {});

    FakeWebSocket.all.at(-1).drop();        // failure 1 -> retry after 1 s
    mock.timers.tick(999);
    assert.equal(FakeWebSocket.all.length, 1);
    mock.timers.tick(1);
    assert.equal(FakeWebSocket.all.length, 2);
    FakeWebSocket.all.at(-1).drop();        // failure 2 -> retry after 2 s
    mock.timers.tick(2000);
    assert.equal(FakeWebSocket.all.length, 3);
    mock.timers.tick(1000);                 // no SignalR subscription yet
    assert.deepEqual(invoked, []);
    FakeWebSocket.all.at(-1).drop();        // failure 3 -> fallback starts, retry after 4 s
    mock.timers.tick(250);
    assert.deepEqual(invoked.at(-1), ['SubscribeSpectrum', ['A']]);

    mock.timers.tick(4000);
    assert.equal(FakeWebSocket.all.length, 4);
    FakeWebSocket.all.at(-1).open();        // socket works: SignalR groups are released
    assert.deepEqual(invoked.at(-1), ['SubscribeSpectrum', []]);
    assert.deepEqual(FakeWebSocket.all.at(-1).sent, ['A']);
    stop(); mock.timers.reset();
});
