// Radio Web Control – the CW Paddle page's key-port list and status line,
// shared by YWC and IWC. Pure: it turns the server's CwKeyLineStatus reply
// into options and text, so the rules are testable without MIDI or audio.
//
// The two servers reply with different fields, and the rules follow them:
//   catPort (YWC): the CAT port can never be the key port, so it is listed
//                  but disabled.
//   civPort (IWC): the CI-V port IS allowed. On an original IC-7300 it is
//                  also the key port, and IWC keys it through the handle it
//                  already holds. It is only labelled.
//   tested/platform (YWC): keying works on every OS but has only been tried
//                  on Windows, so say so rather than hide it (Fabio, D#274).
//                  No note when the server does not say (IWC).

const same = (a, b) => !!a && !!b && a.toUpperCase() === b.toUpperCase();

export function keyPortOptions(st) {
    const options = [{ label: 'Dry run: log only', value: '', disabled: false }];
    for (const p of st?.ports ?? []) {
        if (same(p.name, st.catPort)) {
            options.push({ label: `${p.description} - the CAT port, not allowed`, value: p.name, disabled: true });
        } else if (same(p.name, st.civPort)) {
            options.push({ label: `${p.description} - the CI-V port`, value: p.name, disabled: false });
        } else {
            options.push({ label: p.description, value: p.name, disabled: false });
        }
    }
    return options;
}

export function keyPortStatusText(st, keyPort, noPortText) {
    const untested = st?.tested === false
        ? ` Not tested on ${st.platform || 'this system'} yet: watch the timing in each SUMMARY line.`
        : '';
    return ((keyPort ? '' : noPortText) + untested).trim();
}

// The key line's signal as the page shows it and sends it: "RTS", or "DTR"
// for anything else (DTR was the only choice before RTS was added).
export function keySignalName(signal) {
    return String(signal ?? '').trim().toUpperCase() === 'RTS' ? 'RTS' : 'DTR';
}
