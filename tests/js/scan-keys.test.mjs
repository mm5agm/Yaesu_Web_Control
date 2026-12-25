// The SCAN key says why a scan stopped, unless the operator stopped it
// (Toine, IWC D#318: a bank scan stopped and the key said nothing).
import { test } from 'node:test';
import assert from 'node:assert/strict';

const store = new Map([['rwc.listScan.source', 'list']]);
globalThis.localStorage = { getItem: k => store.get(k) ?? null, setItem: (k, v) => store.set(k, String(v)) };
globalThis.document = { createElement: () => ({ dataset: {}, appendChild() {}, addEventListener() {} }) };
globalThis.Option = class {};
const { scanKeys } = await import('../../js/radio-panel/scan-keys.js');

async function subAfter(stoppedBy) {
    const answer = { scanning: true };
    globalThis.fetch = async url => ({
        ok: true,
        json: async () => String(url).includes('radio-support') ? { scanning: true }
            : answer.scanning ? { scanning: true, source: 'list' } : { scanning: false, source: 'list', stoppedBy },
    });
    let sub;
    const panel = { setKey: (id, s) => { if (id === 'scan' && 'sub' in s) sub = s.sub; } };
    await new Promise(done => {
        scanKeys(panel, { onStart: () => { answer.scanning = false; }, onStop: done });
    });
    return sub;
}

for (const [why, text] of [['signal', 'SIGNAL'], ['tuned', 'TUNED'], ['transmit', 'TX'],
    ['disconnected', 'NO RADIO'], ['error', 'FAILED'], ['radio', 'ENDED'], ['operator', '']]) {
    test(`stopped by ${why}: "${text}"`, async () => assert.equal(await subAfter(why), text));
}
