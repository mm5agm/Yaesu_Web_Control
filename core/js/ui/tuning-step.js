// tuning-step.js — the app's single tuning-step instance, plus the wiring that
// keeps the ways of setting it in agreement: the frequency display's digits,
// the spectrum wheel's Step box, the voice nudge dropdowns and a voice "set
// step" command.
//
// Shared by YWC and IWC. The app is read from `<html data-app="ywc|iwc">`
// (both apps' layouts set it; an older page without it falls back on IWC's
// `data-gauge-faces="icom"`, then YWC). The app decides three things only:
//   - the window names site.js (a classic script, not a module) reads:
//     window.ywcTuningStep / window.iwcTuningStep and friends;
//   - the localStorage prefix, so nobody's saved step is lost on upgrade;
//   - which server-rendered voice nudge values to reconcile with on load
//     (window.ywcVoiceNudgeStepHzA / window.iwcVoiceNudgeStepHzA ...).
//
// Deliberately NOT seeded from the voice nudge step on load. That setting
// defaults to 10 kHz, and seeding from it would silently make the spectrum wheel
// ten times coarser for every voice user on upgrade. The wheel keeps its old
// 1 kHz default until somebody changes it; after that the two follow each other.
//
// First written in YWC, where Bruce VK2RT asked for it in discussion #168, and
// ported to IWC; merged here on 2026-12-10.

import { TuningStepStore, TUNING_STEPS, formatTuningStep }
    from '../tuning/tuning-step-store.js?v=1';

/** 'ywc' or 'iwc', from the page's <html> element. */
export function appPrefix(doc = globalThis.document) {
    const ds = doc?.documentElement?.dataset ?? {};
    if (ds.app === 'ywc' || ds.app === 'iwc') return ds.app;
    return ds.gaugeFaces === 'icom' ? 'iwc' : 'ywc';
}

const APP = appPrefix();

// The instance lives on `window`, not in this module, and that is deliberate.
//
// A module's identity is its full URL, query string included. Index.cshtml
// imports this file as `?v=<AppVersion>`, spectrum-panel.js imports it as
// `?v=1` or plain, so the browser evaluates it TWICE and each copy would own a
// separate store. The frequency display would then set one store and the
// spectrum wheel would read the other, so clicking a digit changed the Step box
// but not the wheel -- which is exactly what happened on 2026-09-20.
function existingStore() {
    // Duck-typed rather than `instanceof`: a second copy of the store module
    // has its own class object, so `instanceof` would reject a perfectly good
    // store created by the other copy.
    const candidate = globalThis.window ? window[APP + 'TuningStep'] : null;
    return (candidate
        && typeof candidate.get       === 'function'
        && typeof candidate.set       === 'function'
        && typeof candidate.subscribe === 'function')
        ? candidate
        : null;
}

export const tuningStep = existingStore() ?? new TuningStepStore({
    storageKeyPrefix: APP + '.tuningStep.',
});

// Steps the voice nudge API will accept. 1 MHz and 10 MHz are offered on the
// wheel but have no voice phrase and are rejected by the controller, so a wheel
// step that large simply doesn't propagate to the voice setting.
export const VOICE_VALID_STEPS = [1, 10, 100, 1_000, 10_000, 100_000];

// Classic scripts (site.js) can't import, so expose the bits they need.
window[APP + 'TuningStep']       = tuningStep;
window[APP + 'TuningSteps']      = TUNING_STEPS;
window[APP + 'FormatTuningStep'] = formatTuningStep;

/**
 * Announce into the page's live region: YWC's `vfoStatusAnnounce` span, or
 * site.js's shared `_sr_live` region where there is none (IWC). Cleared first
 * so a screen reader re-reads an identical message: A and B can reach the same
 * value and the user needs to hear which one moved.
 */
function announce(message) {
    const el = document.getElementById('vfoStatusAnnounce')
            ?? document.getElementById('_sr_live');
    if (!el || !message) return;
    el.textContent = '';
    requestAnimationFrame(() => { el.textContent = message; });
}

/**
 * Push a step change out to the voice nudge setting, so "tune up" moves the
 * dial by the same amount the wheel does. Skipped when the value has no voice
 * equivalent, and silent on failure: voice can be compiled out (YWC's net10.0
 * CAT-only host), so a 404 here is a normal configuration, not a fault.
 */
async function syncVoiceNudgeStep(vfo, stepHz) {
    if (!VOICE_VALID_STEPS.includes(stepHz)) return;

    const select = document.getElementById('voiceNudgeStepSelect' + vfo);
    if (select && select.value !== String(stepHz)) select.value = String(stepHz);

    try {
        await fetch('/api/voice/nudge-step', {
            method:  'POST',
            headers: { 'Content-Type': 'application/json' },
            body:    JSON.stringify({ stepHz, vfo }),
        });
    } catch { /* voice not present on this host */ }
}

/**
 * Bring the voice nudge step into line with the wheel step once, on load.
 *
 * The voice nudge dropdown is server-rendered from appsettings; the store
 * restores the wheel step from localStorage afterwards. Nothing reconciled the
 * two, and they have different defaults -- 10 kHz for the voice nudge, 1 kHz
 * for the wheel -- so a page load could show 1 kHz on the Step box and 10 kHz
 * on the voice dropdown, with no way to tell which one "tune up" would use.
 * Found in IWC by Colin on 2026-09-22; YWC had the same gap until this merge.
 *
 * The wheel's value wins: it is the one the operator last chose on this
 * machine. Nothing is sent when the two already agree.
 */
function reconcileVoiceNudgeStepOnLoad() {
    for (const vfo of ['A', 'B']) {
        // Server-rendered by Index.cshtml. Absent on any other page, which is
        // not an error -- there is simply no voice dropdown there to reconcile.
        const serverHz = Number(window[APP + 'VoiceNudgeStepHz' + vfo]);
        if (!Number.isFinite(serverHz) || serverHz <= 0) continue;

        const wheelHz = tuningStep.get(vfo);
        if (wheelHz !== serverHz) syncVoiceNudgeStep(vfo, wheelHz);
    }
}

// Guarded for the same reason the store is: a second copy of this module must
// not add a second announcement and a second voice POST for every change.
if (!window[APP + 'TuningStepWired']) {
    window[APP + 'TuningStepWired'] = true;

    reconcileVoiceNudgeStepOnLoad();

    tuningStep.subscribe((vfo, stepHz, meta) => {
        if (meta.silent !== true) {
            announce(`VFO ${vfo} tuning step ${formatTuningStep(stepHz)}`);
        }
        // `fromVoice` marks a change that came FROM the voice dropdown, which
        // has already told the server. Echoing it back would be a redundant POST.
        if (meta.fromVoice !== true) syncVoiceNudgeStep(vfo, stepHz);
    });
}
