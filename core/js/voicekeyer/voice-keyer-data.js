// Radio Web Control - SSB voice keyer, pure helpers
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.
//
// No DOM, so tested in tests/js/voice-keyer-data.test.mjs.

/** The line above the buttons: where it will transmit, or why it can't. */
export function statusWords(status) {
    if (!status) return 'Can\'t reach the app';
    const where = [status.vfo && `VFO ${status.vfo}`, status.mode].filter(Boolean).join(' · ');
    if (!status.ready) return status.reason || 'Not ready';
    if (status.transmitting) return `Transmitting · ${where}`;
    return `Ready · ${where}`;
}

/** The line above the buttons while message n is recording. */
export function recordingWords(n, secondsLeft) {
    const left = Math.max(0, Math.ceil(secondsLeft));
    return `Recording message ${n} · speak into the mic · press STOP when done (${left} s left)`;
}

/** A button's own name: trimmed, one line, at most 24 characters; '' means "Message n". */
export function cleanLabel(text) {
    return String(text ?? '').replace(/\s+/g, ' ').trim().slice(0, 24);
}

/** The text on button n. */
export function buttonText(n, label) {
    const l = cleanLabel(label);
    return l ? `${n}  ${l}` : `Message ${n}`;
}

/** Labels from storage: an array of channels strings, whatever was saved. */
export function readLabels(json, channels) {
    let saved = [];
    try { saved = JSON.parse(json ?? '[]'); } catch { saved = []; }
    if (!Array.isArray(saved)) saved = [];
    return Array.from({ length: channels }, (_, i) => cleanLabel(saved[i]));
}
