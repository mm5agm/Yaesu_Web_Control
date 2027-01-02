// Radio Web Control - which CW decoder the operator is reading, FAST or DEEP.
// Shared by Icom Web Control and Yaesu Web Control. Copied into each app's
// wwwroot at build time - see js/README.md. Edit it here, in the core.
//
// Kept with the CW reader's other settings in this browser, so the main page,
// the pop-out window and the log form agree.

export const CW_SETTINGS_KEY = 'cwReaderPanel';

/** 'fast' or 'deep'. FAST unless the operator has chosen otherwise. */
export function chosenDecoder() {
    try {
        return JSON.parse(localStorage.getItem(CW_SETTINGS_KEY) || 'null')?.decoder === 'deep' ? 'deep' : 'fast';
    } catch {
        return 'fast';
    }
}
