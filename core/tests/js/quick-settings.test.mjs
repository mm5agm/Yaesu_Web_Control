// The Quick settings list (js/ui/quick-settings.js, a plain script, so it is
// run here in a small stand-in for a browser window). The list itself is
// checked in a real browser by each app's page tests.
//
// Run from the core repo root:  node --test "tests/js/*.test.mjs"

import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import vm from 'node:vm';

const source = readFileSync(new URL('../../js/ui/quick-settings.js', import.meta.url), 'utf8');

function page({ app = 'ywc', quickSkip, boxes = {} } = {}) {
    const listeners = {};
    const window = { addEventListener: (t, f) => { listeners[t] = f; } };
    vm.runInNewContext(source, {
        window,
        document: {
            documentElement: { dataset: { app, quickSkip } },
            addEventListener() { },
            getElementById: id => boxes[id] ?? null,
        },
    });
    return { window, told: detail => listeners['rwc-quick-setting']({ detail }) };
}

test('a change made elsewhere reaches this page and an open Settings page', () => {
    const box = { type: 'checkbox', checked: true };
    const p = page({ app: 'iwc', boxes: { Settings_AutoModeChangeOnTune: box } });
    p.told({ id: 'auto-mode', on: false });
    assert.equal(p.window.iwcAutoModeChangeOnTune, false);
    assert.equal(box.checked, false);
    p.told({ id: 'auto-mode', on: true });
    assert.equal(p.window.iwcAutoModeChangeOnTune, true);
});

test('a page that never follows the band plan is left alone', () => {
    const p = page({ quickSkip: 'auto-mode' });
    p.window.ywcAutoModeChangeOnTune = false;
    p.told({ id: 'auto-mode', on: true });
    assert.equal(p.window.ywcAutoModeChangeOnTune, false);
});

test('a hidden field with the same name is not mistaken for the box', () => {
    const hidden = { type: 'hidden', value: 'true' };
    page({ boxes: { Settings_TxAlertEnabled: hidden } }).told({ id: 'tx-alerts', on: false });
    assert.equal('checked' in hidden, false);
});
