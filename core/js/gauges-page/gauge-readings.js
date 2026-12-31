// gauge-readings.js - from what the hub sends to what each gauge shows. Pure: the
// caller passes the time and calls tick() ten times a second.
//
// The hub reports a meter only when it changes, so averaging is over ticks, not
// messages: a steady carrier settles on its own value.
//
// A gauge here is { id, prop, tx, average, needs, read }:
//   prop     the hub property it listens to
//   tx       it reads only while transmitting; otherwise it rests
//   average  how many ticks to average (1 if left out)
//   needs    { id, min }: hold unless that gauge's value is at least min
//   read     (raw, place) => { f, text, value } or null for "not a reading".
//            f is 0 to 1 along the scale; place is what tick() was given.
//   rest     the words at rest ('0 W'); left out, a gauge at rest says '--'

export const NO_READING = '--';
const PEAK_MS = 2000;
const clamp = f => Math.max(0, Math.min(1, f));

export function createReadings(gauges) {
    const last = {}, m = {};
    let tx = false;
    for (const g of gauges) m[g.id] = { history: [], now: null, peak: 0, peakAt: -Infinity };

    function step(g, place, now) {
        const s = m[g.id], raw = last[g.prop];
        if (g.tx && !tx) { s.history = []; s.now = g.rest ? { f: 0, text: g.rest, value: 0 } : null; return; }
        if (raw === undefined) return;
        // A transmit meter's raw 0 is the server's end of the over, not a reading.
        if (g.tx && raw === 0) { s.history = []; s.now = g.rest ? { f: 0, text: g.rest, value: 0 } : null; return; }
        if (g.needs && !((m[g.needs.id]?.now?.value ?? 0) >= g.needs.min)) return;
        s.history.push(raw);
        while (s.history.length > (g.average ?? 1)) s.history.shift();
        const got = g.read(s.history.reduce((a, b) => a + b, 0) / s.history.length, place);
        if (!got) return;
        s.now = { ...got, f: clamp(got.f) };
        if (g.peak && (s.now.f >= s.peak || now - s.peakAt > PEAK_MS)) { s.peak = s.now.f; s.peakAt = now; }
    }

    return {
        /** A hub property changed. Returns false if no gauge uses it. */
        take(prop, value) {
            if (!gauges.some(g => g.prop === prop)) return false;
            // PowerMeter comes with whether the radio is transmitting.
            const v = Number(typeof value === 'object' && value ? value.value : value);
            if (value != null && Number.isFinite(v)) last[prop] = v;
            return true;
        },
        transmitting(on) { tx = on; },
        tick(place, now) { for (const g of gauges) step(g, place, now); },
        /** { f, text, peak }, f 0 and text '--' when there is no reading. */
        get(id) {
            const s = m[id];
            return s?.now ? { f: s.now.f, text: s.now.text, peak: s.peak } : { f: 0, text: NO_READING, peak: 0 };
        },
    };
}
