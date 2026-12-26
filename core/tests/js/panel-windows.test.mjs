// The radio panel's windows: a lit launcher key closes everything of its
// group at once (Rick W2JAZ, 2026-12-07), and torn-off panels come back torn
// off. The DOM is a stub - just enough elements for the module to build and
// move its windows.
//
// Run from the core repo root:  node --test "tests/js/*.test.mjs"

import { test, beforeEach } from 'node:test';
import assert from 'node:assert/strict';
import { mountPanelWindows } from '../../js/radio-panel/panel-windows.js';

// ── stubs ────────────────────────────────────────────────────────────────────

class ClassList {
    constructor() { this.set = new Set(); }
    toggle(c, on) { if (on ?? !this.set.has(c)) this.set.add(c); else this.set.delete(c); }
    contains(c) { return this.set.has(c); }
}
function el(tag) {
    const handlers = {};
    const e = {
        tagName: tag, className: '', textContent: '', title: '', hidden: false, type: '',
        style: {}, dataset: {}, classList: new ClassList(), children: [], parentElement: null,
        isConnected: false,
        get lastChild() { return this.children[this.children.length - 1] ?? null; },
        get childElementCount() { return this.children.length; },
        get offsetWidth() { return 1600; }, get offsetHeight() { return 900; },
        getBoundingClientRect() { return { width: 1600, height: 900 }; },
        setAttribute() {}, prepend(k) { this.insertBefore(k, this.children[0] ?? null); },
        addEventListener(t, f) { (handlers[t] ??= []).push(f); },
        click() { for (const f of handlers.click ?? []) f(); },
        append(...kids) { for (const k of kids) this.insertBefore(k, null); },
        insertBefore(k, ref) {
            k.remove();
            const i = ref ? this.children.indexOf(ref) : -1;
            if (i < 0) this.children.push(k); else this.children.splice(i, 0, k);
            k.parentElement = this;
            setConnected(k, this.isConnected);
        },
        remove() {
            const p = this.parentElement;
            if (!p) return;
            p.children.splice(p.children.indexOf(this), 1);
            this.parentElement = null;
            setConnected(this, false);
        },
    };
    return e;
}
function setConnected(e, on) { e.isConnected = on; for (const k of e.children) setConnected(k, on); }

let store;
beforeEach(() => {
    globalThis.document = { createElement: el };
    globalThis.window = { addEventListener() {}, removeEventListener() {} };
    const data = {};
    store = { data, get: (k, d) => (k in data ? data[k] : d), set: (k, v) => { data[k] = v; } };
});

const GROUPS = [
    { id: 'cw', key: 'CW', title: 'CW', pos: [170, 230, 1280, 340], panels: [
        { id: 'keyer', title: 'KEYER', w: 230 },
        { id: 'cwMem', title: 'MEMORIES', w: 300 },
        { id: 'cwReader', title: 'READER' },
        { id: 'cwSend', title: 'SEND', w: 320 },
    ] },
    { id: 'rtty', key: 'RTTY', title: 'RTTY', pos: [330, 380, 1040, 420], panels: [
        { id: 'rttyReader', title: 'TUNER · READER' },
    ] },
];

function mount(extra = {}) {
    const board = el('div'); board.isConnected = true;
    const launcher = el('div');
    const shown = {};
    const w = mountPanelWindows({
        board, launcher, groups: GROUPS, store, prefix: 't.',
        onShow: (g, p, on) => { shown[g + '/' + p] = on; }, ...extra,
    });
    const key = gid => launcher.children[1].children.find(b => b.dataset.group === gid);
    const windowsOnBoard = () => board.children.map(f => f.dataset.win).sort();
    return { w, board, key, shown, windowsOnBoard };
}
// A panel's tear-off key (⧉) is the second-last button in its head.
function tearOff(w, gid, pid) {
    const head = w.slot(gid, pid).parentElement.children[0];
    head.children[head.children.length - 2].click();
}

// ── tests ────────────────────────────────────────────────────────────────────

test('a key with an icon draws it before the name, and the others have none', () => {
    const groups = [{ ...GROUPS[0], icon: 'M1 1h2' }, GROUPS[1]];
    const { key } = mount({ groups });
    const label = id => key(id).children.find(c => c.className === 'rp-skey-label');
    assert.equal(label('cw').textContent, 'CW');
    assert.equal(label('cw').children.length, 1);
    assert.match(label('cw').children[0].innerHTML, /<svg[^>]*><path d="M1 1h2"/);
    assert.equal(label('rtty').children.length, 0);
});

test('the CW key opens the window and lights; pressing it again closes it', () => {
    const { w, key, windowsOnBoard } = mount();
    key('cw').click();
    assert.deepEqual(windowsOnBoard(), ['cw']);
    assert.ok(key('cw').classList.contains('on'));
    key('cw').click();
    assert.deepEqual(windowsOnBoard(), []);
    assert.equal(key('cw').classList.contains('on'), false);
    assert.equal(w.isOpen('cw'), false);
});

test('one press closes the window and every torn-off CW panel together', () => {
    const { w, key, shown, windowsOnBoard } = mount();
    key('cw').click();
    tearOff(w, 'cw', 'cwReader');
    tearOff(w, 'cw', 'cwSend');
    assert.deepEqual(windowsOnBoard(), ['cw', 'cw/cwReader', 'cw/cwSend']);
    key('cw').click();
    assert.deepEqual(windowsOnBoard(), []);
    for (const p of ['keyer', 'cwMem', 'cwReader', 'cwSend']) assert.equal(shown['cw/' + p], false, p);
    assert.equal(key('cw').classList.contains('on'), false);
});

test('torn-off panels alone keep the key lit, and a press closes them', () => {
    const { w, key, windowsOnBoard } = mount();
    key('cw').click();
    for (const p of ['keyer', 'cwMem', 'cwReader', 'cwSend']) tearOff(w, 'cw', p);
    assert.equal(w.isOpen('cw'), false);
    assert.ok(key('cw').classList.contains('on'));
    key('cw').click();
    assert.deepEqual(windowsOnBoard(), []);
});

test('reopening brings the torn-off panels back torn off', () => {
    const { w, key, windowsOnBoard } = mount();
    key('cw').click();
    tearOff(w, 'cw', 'cwReader');
    key('cw').click();
    key('cw').click();
    assert.deepEqual(windowsOnBoard(), ['cw', 'cw/cwReader']);
});

test('which panels were torn off is remembered across a reload', () => {
    let m = mount();
    m.key('cw').click();
    tearOff(m.w, 'cw', 'cwSend');
    m.key('cw').click();
    m = mount();
    assert.deepEqual(m.windowsOnBoard(), []);
    m.key('cw').click();
    assert.deepEqual(m.windowsOnBoard(), ['cw', 'cw/cwSend']);
});

test('the CW key leaves the RTTY window alone', () => {
    const { key, windowsOnBoard } = mount();
    key('rtty').click();
    key('cw').click();
    key('cw').click();
    assert.deepEqual(windowsOnBoard(), ['rtty']);
});

test('a key whose window is out in a browser window still asks the app', () => {
    let asked = 0;
    const { key, windowsOnBoard } = mount({ onLaunch: () => { asked++; return true; } });
    key('cw').click();
    assert.equal(asked, 1);
    assert.deepEqual(windowsOnBoard(), []);
});
