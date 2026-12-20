import test from 'node:test';
import assert from 'node:assert/strict';
import { bandInfo, bandForHz, partAt, isVoicePart, usualSideband, isVoiceMode, modeTile, scanRange, voiceSpots, formatMHz, nextDelay }
    from '../../wwwroot/js/ssb-tiles/ssb-tiles-plan.js';

test('band and part for a frequency', () => {
    assert.equal(bandForHz('Region1', 3_700_000), '80m');
    assert.equal(bandForHz('Region1', 5_362_000), null);
    assert.equal(bandForHz('Region2', 3_950_000), '80m');
    assert.equal(bandForHz('Region1', 3_950_000), null);
    const i = bandInfo('Region1', '20m');
    assert.equal(partAt(i, 14_074_000).name, 'Data');
    assert.equal(partAt(i, 14_025_000).name, 'CW');
    assert.ok(isVoicePart(partAt(i, 14_200_000)));
    assert.ok(isVoicePart(partAt(i, 14_350_000)));   // the top edge counts as voice
});

test('usual sideband: LSB below 10 MHz', () => {
    for (const b of ['160m', '80m', '40m']) assert.equal(usualSideband(b), 'LSB');
    for (const b of ['20m', '17m', '15m', '12m', '10m']) assert.equal(usualSideband(b), 'USB');
});

test('voice modes', () => {
    for (const m of ['LSB', 'USB', 'AM', 'FM', 'FM-N']) assert.ok(isVoiceMode(m));
    for (const m of ['DATA-U', 'CW-U', 'RTTY-L', '', undefined]) assert.ok(!isVoiceMode(m));
    assert.equal(modeTile('CW-L'), 'CW');
    assert.equal(modeTile('FM-N'), 'FM');
});

test('scan stays in the voice part it starts in, or the whole band outside one', () => {
    const i = bandInfo('Region1', '20m');
    assert.deepEqual(scanRange(i, 14_200_000), { loHz: 14_112_000, hiHz: 14_350_000, voice: true });
    assert.deepEqual(scanRange(i, 14_074_000), { loHz: 14_000_000, hiHz: 14_350_000, voice: false });
});

test('voice spots: this band, voice part, no RBN or FT8, newest per call, not too old', () => {
    const now = Date.parse('2026-12-20T12:00:00Z');
    const ago = m => new Date(now - m * 60000).toISOString();
    const spots = [
        { callsign: 'AA9ZZA', frequencyHz: 14_200_000, comment: '', receivedUtc: ago(5) },
        { callsign: 'AA9ZZA', frequencyHz: 14_210_000, comment: '', receivedUtc: ago(1) },
        { callsign: 'AA9ZZB', frequencyHz: 14_074_000, comment: 'FT8', receivedUtc: ago(1) },
        { callsign: 'AA9ZZC', frequencyHz: 14_250_000, comment: 'FT8 -10dB', receivedUtc: ago(1) },
        { callsign: 'AA9ZZD', frequencyHz: 14_260_000, comment: '', receivedUtc: ago(1), isRbn: true },
        { callsign: 'AA9ZZE', frequencyHz: 7_150_000, comment: '', receivedUtc: ago(1) },
        { callsign: 'AA9ZZF', frequencyHz: 14_300_000, comment: 'up 5', receivedUtc: ago(45) },
        { callsign: 'aa9zzg', frequencyHz: 14_330_000, comment: 'loud', receivedUtc: ago(3) },
    ];
    const out = voiceSpots(spots, bandInfo('Region1', '20m'), now);
    assert.deepEqual(out, [
        { call: 'AA9ZZA', hz: 14_210_000, ageMin: 1 },
        { call: 'AA9ZZG', hz: 14_330_000, ageMin: 3 },
    ]);
    assert.deepEqual(voiceSpots(spots, null, now), []);
});

test('frequency text and Stop delays', () => {
    assert.equal(formatMHz(3_700_000), '3.70000 MHz');
    assert.equal(formatMHz(14_237_520), '14.23752 MHz');
    assert.equal(nextDelay(4), 6);
    assert.equal(nextDelay(10), 0);
});
