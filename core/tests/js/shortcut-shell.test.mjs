// shortcut-shell.js: the guards and the capture-phase listener.
// Run from core/:  node --test "tests/js/*.test.mjs"

import { test, beforeEach } from 'node:test';
import assert from 'node:assert/strict';
import {
    installShortcuts, isTypingIntoEditable, isHelpChord, resolveTuneStepHz, resolveBracketTuneStepHz,
} from '../../js/keys/shortcut-shell.js';

// Just enough document for the listener: one keydown handler, a focused
// element, and dialogs by id.
let listener, dialogs;
beforeEach(() => {
    listener = null;
    dialogs = {};
    globalThis.document = {
        activeElement: null,
        addEventListener(type, fn, capture) {
            assert.equal(type, 'keydown');
            assert.equal(capture, true, 'must run in the capture phase');
            listener = fn;
        },
        querySelectorAll: () => [],
        getElementById: id => dialogs[id] || null,
    };
});

function key(k, extra = {}) {
    return {
        key: k, code: extra.code ?? '', shiftKey: false, altKey: false, ctrlKey: false, metaKey: false,
        defaultPrevented: false, prevented: false, stopped: false,
        preventDefault() { this.prevented = true; },
        stopPropagation() { this.stopped = true; },
        ...extra,
    };
}

function fakeHelp(open = false) {
    const calls = [];
    return {
        calls,
        isOpen: () => open,
        open() { open = true; calls.push('open'); },
        close() { open = false; calls.push('close'); },
        scroll(k) { calls.push(`scroll ${k}`); },
    };
}

function install(opts = {}) {
    const handled = [];
    const help = opts.help || fakeHelp();
    installShortcuts({
        help,
        handleKey: e => { handled.push(e.key); return true; },
        ...opts,
    });
    return { help, handled };
}

test('a key goes to handleKey and is marked handled', () => {
    const { handled } = install();
    const e = key('j');
    listener(e);
    assert.deepEqual(handled, ['j']);
    assert.ok(e.prevented);
});

test('Ctrl/Cmd chords, Esc and already-handled keys are left to the browser', () => {
    const { handled } = install();
    for (const e of [key('f', { ctrlKey: true }), key('f', { metaKey: true }), key('Escape'),
        key('j', { defaultPrevented: true })]) {
        listener(e);
        assert.equal(e.prevented, false);
    }
    assert.deepEqual(handled, []);
});

test('no shortcut while typing, or while a named text-entry dialog is open', () => {
    const { handled } = install({ textEntryDialogIds: ['freqKeyboardDialog'] });
    document.activeElement = { tagName: 'INPUT', getAttribute: () => 'text' };
    listener(key('j'));
    document.activeElement = { tagName: 'INPUT', getAttribute: () => 'range' };
    listener(key('i'));
    document.activeElement = null;
    dialogs.freqKeyboardDialog = { open: true };
    listener(key('u'));
    assert.deepEqual(handled, ['i'], 'a slider is not text entry; the keypad is');
});

test('? and h open help instead of reaching handleKey', () => {
    const { help, handled } = install();
    listener(key('?', { shiftKey: true, code: 'Slash' }));
    assert.deepEqual(help.calls, ['open']);
    assert.deepEqual(handled, []);
});

test('while help is open: scroll keys scroll, Esc closes, everything else is swallowed', () => {
    const help = fakeHelp(true);
    const { handled } = install({ help });
    const down = key('ArrowDown');
    listener(down);
    const j = key('j');
    listener(j);
    const shift = key('Shift');
    listener(shift);
    assert.ok(down.prevented && down.stopped);
    assert.ok(j.prevented && j.stopped, 'reading help must not tune');
    assert.equal(shift.prevented, false);
    listener(key('Escape'));
    assert.deepEqual(help.calls, ['scroll ArrowDown', 'close']);
    assert.deepEqual(handled, []);
});

test('whileHelpOpen keys stay live under help', () => {
    const seen = [];
    install({ help: fakeHelp(true), whileHelpOpen: e => { seen.push(e.key); return e.key === 't'; } });
    const t = key('t');
    listener(t);
    assert.deepEqual(seen, ['t']);
    assert.ok(t.prevented);
});

test('passThrough keys are never touched, even with help open (the TX key must still stop TX)', () => {
    const isTx = e => e.key === ' ';
    for (const open of [false, true]) {
        const { handled } = install({ help: fakeHelp(open), passThrough: isTx });
        const space = key(' ', { code: 'Space' });
        listener(space);
        assert.equal(space.prevented, false);
        assert.equal(space.stopped, false);
        assert.deepEqual(handled, []);
    }
});

test('guards and step ladders', () => {
    document.activeElement = { isContentEditable: true };
    assert.equal(isTypingIntoEditable(), true);
    document.activeElement = { tagName: 'SELECT' };
    assert.equal(isTypingIntoEditable(), true);
    assert.equal(isHelpChord(key('h', { code: 'KeyH' })), true);
    assert.equal(isHelpChord(key('H', { code: 'KeyH', shiftKey: true })), false);
    assert.deepEqual([{}, { shiftKey: true }, { altKey: true }, { shiftKey: true, altKey: true }].map(resolveTuneStepHz),
        [100, 1000, 10000, 0]);
    assert.deepEqual([{}, { shiftKey: true }].map(resolveBracketTuneStepHz), [1, 50]);
});
