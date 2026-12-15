// Radio Web Control - QSO recorder, pure helpers
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.
//
// Words and numbers for the recorder page. No DOM, so tested in
// tests/js/recorder-data.test.mjs.

/** 75 -> '1:15', 3723 -> '1:02:03'. */
export function formatDuration(seconds) {
    const s = Math.max(0, Math.floor(Number(seconds) || 0));
    const h = Math.floor(s / 3600), m = Math.floor(s / 60) % 60, r = s % 60;
    const mm = h ? String(m).padStart(2, '0') : String(m);
    return (h ? `${h}:` : '') + `${mm}:${String(r).padStart(2, '0')}`;
}

/** 1536000 -> '1.5 MB'. */
export function formatBytes(bytes) {
    const b = Math.max(0, Number(bytes) || 0);
    if (b < 1024) return `${b} B`;
    if (b < 1024 * 1024) return `${Math.round(b / 1024)} KB`;
    if (b < 1024 ** 3) return `${(b / 1024 / 1024).toFixed(1)} MB`;
    return `${(b / 1024 ** 3).toFixed(2)} GB`;
}

/** -90 dBFS -> 0, 0 dBFS -> 100, for the level bar. */
export function levelPercent(db) {
    const d = Number(db);
    if (!Number.isFinite(d)) return 0;
    return Math.round(Math.min(100, Math.max(0, (d + 60) / 60 * 100)));
}

/** Words for the level: too quiet, good, or clipping. */
export function levelWords(db) {
    const d = Number(db);
    if (!Number.isFinite(d) || d <= -60) return 'no audio';
    if (d < -30) return 'quiet';
    if (d >= -1) return 'clipping: turn the radio\'s USB audio level down';
    return 'good';
}

/**
 * What a recording's name says:
 * '2026-12-03_143205Z_14.074MHz_USB_G4ABC.wav' ->
 * { when: '2026-12-03 14:32:05Z', mhz: '14.074', mode: 'USB', call: 'G4ABC' }.
 * Fields it can't find are ''.
 */
export function describeName(name) {
    const out = { when: '', mhz: '', mode: '', call: '' };
    const m = /^(\d{4}-\d{2}-\d{2})_(\d{2})(\d{2})(\d{2})Z((?:_[A-Z0-9.\-]+)*?)(?:_take\d+)?\.wav$/i.exec(String(name ?? ''));
    if (!m) return out;
    out.when = `${m[1]} ${m[2]}:${m[3]}:${m[4]}Z`;
    const parts = m[5].split('_').filter(Boolean);
    if (parts[0] && /^\d+\.\d+MHz$/i.test(parts[0])) out.mhz = parts.shift().replace(/MHz$/i, '');
    if (parts[0]) out.mode = parts.shift();
    if (parts[0]) out.call = parts.shift().replace(/-/g, '/');
    return out;
}
