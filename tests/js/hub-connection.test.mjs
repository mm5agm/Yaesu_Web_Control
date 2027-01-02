// What a page does when its app closes (js/hub/hub-connection.js, a plain
// script, so it is run here in a small stand-in for a browser window).
//
// Run from the core repo root:  node --test "tests/js/*.test.mjs"

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import vm from 'node:vm';

const source = readFileSync(new URL('../../js/hub/hub-connection.js', import.meta.url), 'utf8');

function page({ app = 'ywc', hostname = 'localhost', modeControls = [] } = {}) {
    const seen = { closed: 0, reloads: 0, boxes: [], ticks: [], timers: [], fetch: () => Promise.resolve(), now: 0 };
    const element = tag => ({
        tag, style: {}, children: [], attrs: {}, listeners: {},
        setAttribute(k, v) { this.attrs[k] = v; },
        addEventListener(t, f) { this.listeners[t] = f; },
        appendChild(c) { this.children.push(c); },
        showModal() { this.modal = true; },
        remove() { seen.boxes.splice(seen.boxes.indexOf(this), 1); },
    });
    const docListeners = {};
    const makeConn = () => ({
        state: 'Connected', handlers: [], stops: 0, starts: 0,
        on(_, f) { this.handlers.push(f); },
        stop() { this.stops++; this.state = 'Disconnected'; return Promise.resolve(); },
        start() { this.starts++; return Promise.resolve(); },
        send(update) { this.handlers.forEach(f => f(update)); },
    });
    class HubConnectionBuilder {
        withUrl() { return this; }
        withAutomaticReconnect() { return this; }
        build() { return makeConn(); }
    }
    const window = { innerWidth: 1000, innerHeight: 800, close: () => { seen.closed++; } };
    vm.runInNewContext(source, {
        window, Promise,
        Date: { now: () => seen.now },
        location: { hostname, href: 'http://x/radio', reload: () => { seen.reloads++; } },
        signalR: { HubConnectionBuilder, HubConnectionState: { Disconnected: 'Disconnected' } },
        setTimeout: f => seen.timers.push(f), clearTimeout: () => { },
        setInterval: f => { seen.ticks.push(f); },
        fetch: () => seen.fetch(),
        document: {
            visibilityState: 'visible',
            documentElement: { getAttribute: () => app },
            addEventListener: (t, f) => { (docListeners[t] ??= []).push(f); },
            createElement: element,
            querySelectorAll: () => modeControls.map(at => ({ getBoundingClientRect: () => at })),
            body: { appendChild: b => seen.boxes.push(b) },
        },
    });
    return { seen, connect: () => window.rwcHubConnection('/radioHub'),
             show: () => docListeners.visibilitychange.forEach(f => f()) };
}

const shutdown = extra => ({ property: 'ServerShutdown', value: true, ...extra });
const settle = () => new Promise(r => setImmediate(r));

test('other updates leave the page alone', () => {
    const p = page(), c = p.connect();
    c.send({ property: 'FrequencyA', value: 14074000 });
    c.send(null);
    assert.equal(p.seen.boxes.length, 0);
    assert.equal(c.stops, 0);
});

test('closing covers the page once, names the app and stops every connection', () => {
    const p = page({ app: 'iwc' }), a = p.connect(), b = p.connect();
    a.send(shutdown());
    b.send(shutdown());
    assert.equal(p.seen.boxes.length, 1);
    const [box] = p.seen.boxes;
    assert.equal(box.modal, true);
    assert.equal(box.children[0].textContent, 'Icom Web Control has closed');
    assert.match(box.children[1].textContent, /no longer controls the radio/);
    assert.deepEqual([a.stops, b.stops], [1, 1]);
    assert.equal(p.seen.closed, 0, 'an ordinary exit leaves the tab open');
    box.children[2].listeners.click();
    assert.equal(p.seen.reloads, 1);
});

test('coming back to a closed page does not reconnect it', () => {
    const p = page(), c = p.connect();
    c.send(shutdown());
    p.show();
    assert.equal(c.starts, 0);
});

test('when another copy takes over, a page on this PC closes', () => {
    const here = page();
    here.connect().send(shutdown({ closePage: true }));
    assert.equal(here.seen.closed, 1);
    assert.equal(here.seen.boxes.length, 1, 'the notice is there if the browser refuses');
});

test('a page on another device stays, with the notice', () => {
    const tablet = page({ hostname: '192.168.1.20' });
    tablet.connect().send(shutdown({ closePage: true }));
    assert.equal(tablet.seen.closed, 0);
    assert.equal(tablet.seen.boxes.length, 1);
});

test('a restart reloads the page once the app has gone and come back', async () => {
    const p = page();
    p.connect().send(shutdown({ restart: true }));
    assert.equal(p.seen.boxes[0].children[0].textContent, 'Yaesu Web Control is restarting');
    const [tick] = p.seen.ticks;
    tick(); await settle();
    assert.equal(p.seen.reloads, 0, 'the old one is still answering');
    p.seen.fetch = () => Promise.reject(new Error('refused'));
    tick(); await settle();
    p.seen.fetch = () => Promise.resolve();
    tick(); await settle();
    assert.equal(p.seen.reloads, 1);
});

test('the RTTY tuner holding the mode is said beside the mode control', () => {
    const p = page({ modeControls: [{ width: 0, height: 0 }, { left: 40, top: 100, bottom: 130, width: 300, height: 30 }] });
    const c = p.connect(), other = p.connect();
    c.send({ property: 'ModeHeld', value: 'RTTY-L' });
    other.send({ property: 'ModeHeld', value: 'RTTY-L' });
    assert.equal(p.seen.boxes.length, 1, 'two connections on one page say it once');
    const box = p.seen.boxes[0];
    assert.match(box.textContent, /RTTY tuner is open.*RTTY-L.*Close the tuner/);
    assert.match(box.style.cssText, /left:40px;top:136px/);
    assert.match(box.style.cssText, /pointer-events:none/);
    p.seen.timers.at(-1)();
    assert.equal(p.seen.boxes.length, 0, 'it goes again by itself');
});

test('near the foot of the page it goes above the mode control', () => {
    const p = page({ modeControls: [{ left: 900, top: 740, bottom: 780, width: 90, height: 40 }] });
    p.connect().send({ property: 'ModeHeld', value: 'RTTY-U' });
    assert.match(p.seen.boxes[0].style.cssText, /left:572px;bottom:66px/);
});

test('a page with no mode control says nothing about it', () => {
    const p = page();
    p.connect().send({ property: 'ModeHeld', value: 'RTTY-L' });
    assert.equal(p.seen.boxes.length, 0);
});
