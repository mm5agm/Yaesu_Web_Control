// SSB Tiles (#332): the page. Polls GET /api/ssbtiles/status twice a second
// (which also keeps a scan going) and the DX cluster spots every 15 seconds.
//
// Tile names are what Windows Voice Access and switch software read out, so
// they are short and fixed: "Spot 1" to "Spot 6", "Scan up", "Scan down",
// "Stop", "Fine up", "Fine down", "Back", "Fast" or "Slow", "Resume",
// "Band and mode", "More spots", "Stop goes back", "Main page".
//
// The tiles are redrawn only when what they show changes, so a click that
// takes a switch user a second to press and release is never lost to a redraw.

import { BANDS, bandInfo, bandForHz, partAt, isVoicePart, usualSideband, isVoiceMode, MODE_CODES, MODES, modeTile,
         scanRange, voiceSpots, formatMHz, DELAYS, nextDelay } from "./ssb-tiles-plan.js";
import { calibrateNumeric, loadFromBackend } from "../calibration/calibration-engine.js";
import { sMeterFraction, sMeterText } from "../radio-panel/panel-math.js";

const $ = id => document.getElementById(id);
const region = document.body.dataset.bandPlan || "Region1";
const PER_PAGE = 6;
const FAST_HZ = 2000, SLOW_HZ = 250, FINE_HZ = 100;
const CLS = { CW: "cw", Data: "data", Voice: "voice", "Voice (FM)": "voice" };
const KEY_FAST = "ywc.ssbTiles.fast", KEY_DELAY = "ywc.ssbTiles.delay";

let st = null;                 // last /api/ssbtiles/status
let view = "tune";             // tune | band
let page = 0;
let spots = [];
let fast = localStorage.getItem(KEY_FAST) !== "0";
let delay = DELAYS.includes(+localStorage.getItem(KEY_DELAY)) && localStorage.getItem(KEY_DELAY) !== null ? +localStorage.getItem(KEY_DELAY) : 4;
let dir = 1;                   // last scan direction, for Resume
let note = "", noteErr = false;
let prevKind = "";
let busy = false;

const band = () => (st ? bandForHz(region, st.frequency) : null);
const info = () => bandInfo(region, band());

function say(text, isError = false) { note = text; noteErr = isError; draw(); }

async function post(url, body) {
    try {
        const r = await fetch(url, { method: "POST", headers: { "Content-Type": "application/json" }, body: JSON.stringify(body ?? {}) });
        const data = await r.json().catch(() => ({}));
        if (!r.ok) { say(data.error || `The radio didn't take that (${r.status}).`, true); return null; }
        return data;
    } catch {
        say("YWC didn't answer. Is it still running?", true);
        return null;
    }
}

// Voices need LSB, USB, AM or FM. Coming from FT8 the radio is in DATA.
async function ensureVoiceMode() {
    if (isVoiceMode(st?.mode)) return true;
    const sb = usualSideband(band());
    if (!await post("/api/cat/mode/a", { mode: MODE_CODES[sb] })) return false;
    if (st) st.mode = sb;
    return sb;
}

async function move(kind, d) {
    const i = info();
    if (!i) return say("This band isn't one SSB Tiles knows. Click Band and mode.", true);
    const changed = await ensureVoiceMode();
    if (changed === false) return;
    const range = scanRange(i, st.frequency);
    const rateHz = kind === "fine" ? FINE_HZ : fast ? FAST_HZ : SLOW_HZ;
    if (kind === "scan") dir = d;
    if (await post("/api/ssbtiles/move", { kind, direction: d, rateHz, loHz: range.loHz, hiHz: range.hiHz })) {
        st.kind = kind; st.direction = d;
        say(typeof changed === "string" ? `Mode set to ${changed} for voice.` : "");
    }
}

async function onClick(id) {
    if (id === "sup" || id === "sdown") return move("scan", id === "sup" ? 1 : -1);
    if (id === "fup" || id === "fdown") return move("fine", id === "fup" ? 1 : -1);
    if (id === "resume") return move("scan", dir);
    if (id === "speed") {
        fast = !fast;
        localStorage.setItem(KEY_FAST, fast ? "1" : "0");
        if (st?.kind === "scan") return move("scan", st.direction || dir);
        return say(fast ? "Scan is fast now: 2 kHz a second." : "Scan is slow now: 250 Hz a second.");
    }
    if (id === "delay") {
        delay = nextDelay(delay);
        localStorage.setItem(KEY_DELAY, String(delay));
        return say(`Stop now goes back ${delay} s. Set it to how long it takes you to reach Stop.`);
    }
    if (id === "stop") {
        const scanning = st?.kind === "scan";
        const r = await post("/api/ssbtiles/stop", { backSeconds: delay });
        if (!r) return;
        if (st) { st.kind = ""; if (r.frequency) st.frequency = r.frequency; }
        return say(scanning && delay && r.frequency ? `Stopped, and went back ${delay} s to where you were when you heard it.` : "Stopped.");
    }
    if (id === "back") {
        const r = await post("/api/ssbtiles/back", { backSeconds: delay });
        if (!r) return;
        if (!r.frequency) return say("Back works after a scan: it goes 2 seconds further back each time.");
        st.frequency = r.frequency;
        return say(r.atStart ? "That's where the scan started. It can't go further back." : `Back ${r.backSeconds} s from where you clicked Stop.`);
    }
    if (id === "next") { page = (page + 1) % Math.max(1, Math.ceil(spots.length / PER_PAGE)); return say(""); }
    if (id === "bandbtn") { view = "band"; return say(""); }
    if (id === "side") { view = "tune"; return say(""); }
    if (id.startsWith("spot")) {
        const s = spots[page * PER_PAGE + +id.slice(4)];
        if (!s) return;
        await post("/api/ssbtiles/forget");
        const changed = await ensureVoiceMode();
        if (changed === false) return;
        if (await post("/api/cat/frequency/a", { frequencyHz: s.hz })) {
            st.frequency = s.hz;
            say(`Tuned to ${s.call}.` + (typeof changed === "string" ? ` Mode set to ${changed}.` : ""));
        }
        return;
    }
    if (id.startsWith("md")) {
        const m = id.slice(2);
        if (await post("/api/cat/mode/a", { mode: MODE_CODES[m] })) {
            st.mode = m === "CW" ? "CW-U" : m;
            const sb = usualSideband(band());
            say(`Mode ${m}.` + (m !== sb ? ` Voice stations on ${band() ?? "this band"} use ${sb}.` : "") + " Back to tuning when you are ready.");
        }
        return;
    }
    if (id.startsWith("b") && BANDS.includes(id.slice(1))) {
        const nb = id.slice(1);
        await post("/api/ssbtiles/forget");
        const r = await post("/api/cat/band/a", { band: nb });
        if (!r) return;
        const i = bandInfo(region, nb);
        let hz = r.frequency || i.startHz;
        if (!isVoicePart(partAt(i, hz)) && await post("/api/cat/frequency/a", { frequencyHz: i.startHz })) hz = i.startHz;
        st.frequency = hz;
        const sb = usualSideband(nb);
        if (await post("/api/cat/mode/a", { mode: MODE_CODES[sb] })) st.mode = sb;
        page = 0;
        await loadSpots();
        say(`${nb}, mode ${sb}. Pick another mode, or Back to tuning.`);
    }
}

// ── Drawing ──────────────────────────────────────────────────────────────
const esc = s => String(s).replace(/[&<>"]/g, c => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" }[c]));
const tile = (id, big, small = "", cls = "", lab = "") =>
    `<button type="button" class="t ${cls}" id="${id}" aria-label="${esc(lab || big)}"><b>${esc(big)}</b>${small ? `<span>${esc(small)}</span>` : ""}</button>`;
const pair = (title, cls, a, b) => `<div class="t pair ${cls}"><span>${esc(title)}</span><div>${a}${b}</div></div>`;
const half = (id, txt, lab, on) => `<button type="button" id="${id}" aria-label="${lab}"${on ? ' class="on"' : ""}>${txt}</button>`;

function gridHtml() {
    const kind = st?.kind || "", d = st?.direction || 0, b = band();
    const mode = st?.mode || "";
    const stopTile = tile("stop", "Stop", view !== "tune" ? "scan or fine" : st?.kind === "fine" ? "stays here" : `goes back ${delay} s`, "", "Stop");
    if (view === "band") {
        const sb = usualSideband(b);
        const bt = k => tile("b" + k, k, k === b ? "now" : "", k === b ? "blue on" : "blue", k);
        const mt = k => tile("md" + k, k, modeTile(mode) === k ? "now" : k === sb ? "usual here" : "", modeTile(mode) === k ? "teal on" : "teal", k);
        return '<div class="lbl">Band</div>' + BANDS.slice(0, 4).map(bt).join("") + stopTile
            + BANDS.slice(4).map(bt).join("") + tile("side", "Back to tuning", `${b ?? ""} ${mode}`, "blue", "Back to tuning")
            + `<div class="lbl">Mode <span>· ${b ? `${sb} is the usual one for voice on ${b}` : ""}</span></div>`
            + MODES.map(mt).join("");
    }
    const pages = Math.max(1, Math.ceil(spots.length / PER_PAGE));
    if (page >= pages) page = 0;
    const sp = i => {
        const s = spots[page * PER_PAGE + i];
        if (!s) return `<div class="t empty"><span>No spot</span></div>`;
        const on = st && Math.abs(s.hz - st.frequency) < 50 ? "on" : "";
        return `<button type="button" class="t spot ${on}" id="spot${i}" aria-label="Spot ${i + 1}"><small>Spot ${i + 1}</small>`
            + `<b>${esc(s.call)}</b><span>${(s.hz / 1e6).toFixed(4)} · ${s.ageMin} min ago</span></button>`;
    };
    return sp(0) + sp(1) + sp(2)
        + pair("Scan: keeps going until Stop", "teal", half("sdown", "◀ Down", "Scan down", kind === "scan" && d < 0), half("sup", "Up ▶", "Scan up", kind === "scan" && d > 0))
        + stopTile
        + sp(3) + sp(4) + sp(5)
        + pair("Fine: glides 100 Hz a second", "", half("fdown", "◀ Down", "Fine down", kind === "fine" && d < 0), half("fup", "Up ▶", "Fine up", kind === "fine" && d > 0))
        + tile("back", "Back 2 s", st?.canGoBack ? "further back" : "after a scan", "blue", "Back")
        + tile("speed", fast ? "Fast" : "Slow", fast ? "2 kHz a second · click for slow" : "250 Hz a second · click for fast", "teal" + (fast ? "" : " on"))
        + tile("resume", "Resume", `scan ${dir > 0 ? "up" : "down"} again`, "teal", "Resume")
        + tile("bandbtn", "Band and mode", `${b ?? "other band"} ${mode}`, "blue", "Band and mode")
        + tile("next", "More spots", pages > 1 ? `page ${page + 1} of ${pages}` : spots.length ? "no more on this band" : "none yet", "", "More spots")
        + tile("delay", "Stop goes back", `${delay} s · click to change`, "", "Stop goes back")
        + `<a class="t" id="home" href="/tiles" aria-label="Tiles pages"><b>Tiles pages</b><span>back to the list</span></a>`;
}

function bandBar(i, hz) {
    if (!i) return "";
    const p = k => (k - i.loHz) / (i.hiHz - i.loHz) * 100;
    let h = "";
    for (const part of i.parts) {
        const w = p(part.hiHz) - p(part.loHz);
        h += `<em class="${CLS[part.name] || "other"}" style="left:${p(part.loHz)}%;width:${w}%">${w >= 6 ? part.name : ""}</em>`;
    }
    h += `<u style="left:6px">${(i.loHz / 1e6).toFixed(3)}</u><u style="right:6px">${(i.hiHz / 1e6).toFixed(3)}</u>`;
    for (const s of spots) h += `<s style="left:${p(s.hz)}%"></s>`;
    if (hz >= i.loHz && hz <= i.hiHz) h += `<i style="left:${p(hz)}%"></i>`;
    return h;
}

const STOPPED_BY = {
    edge: "That's the end of the voice part of the band. Scan the other way, or change band.",
    transmit: "Scan stopped because the radio went to transmit.",
    dial: "Scan stopped because the dial was turned.",
    page: "Scan stopped because this page lost touch with YWC.",
    radio: "Scan stopped: the radio didn't take a frequency change.",
};

function lineText() {
    if (note) return note;
    if (!st) return "Waiting for YWC…";
    if (!st.connected) return "The radio isn't connected.";
    if (st.transmitting) return "Transmitting.";
    const b = band(), i = info(), part = partAt(i, st.frequency);
    if (st.kind === "scan") return `Scanning ${st.direction > 0 ? "up" : "down"}, ${fast ? "fast" : "slow"}. Click Stop when you hear something.`;
    if (st.kind === "fine") return `Gliding ${st.direction > 0 ? "up" : "down"}, 100 Hz a second. Click Stop when the voice sounds right.`;
    if (!b) return "This band isn't one SSB Tiles knows. Click Band and mode.";
    if (!isVoiceMode(st.mode)) return `The radio is in ${st.mode || "another mode"}, so voices won't sound right. Scan or a spot sets ${usualSideband(b)}, or click Band and mode.`;
    if (!isVoicePart(part)) return `This is the ${part.name} part of the band, so you won't hear voices. Click a spot, or Scan.`;
    return spots.length ? "Click a spot, or Scan." : "No voice spots on this band yet. Scan to look for stations.";
}

let lastGrid = "";
function draw() {
    const g = gridHtml();
    if (g !== lastGrid) {
        const keep = document.activeElement?.id;
        $("grid").innerHTML = g;
        $("grid").classList.toggle("bandview", view === "band");
        lastGrid = g;
        if (keep && $(keep)) $(keep).focus({ preventScroll: true });
    }
    head();
}

function head() {
    const hz = st?.frequency || 0, b = band(), i = info(), part = partAt(i, hz);
    $("freq").textContent = hz ? formatMHz(hz) : "—";
    $("mode").textContent = `${b ?? ""} ${st?.mode ?? ""}`.trim();
    $("seg").textContent = part ? `${part.name} part` : "";
    $("seg").className = part ? CLS[part.name] || "other" : "";
    const s = st && !st.transmitting ? calibrateNumeric("SMETER", st.sMeter) : 0;
    $("sval").textContent = sMeterText(s);
    $("bar").style.width = sMeterFraction(s) * 100 + "%";
    const stEl = $("state");
    stEl.textContent = !st?.connected ? "Not connected" : st.transmitting ? "Transmitting"
        : st.kind === "scan" ? `Scanning ${fast ? "fast" : "slow"}` : st.kind === "fine" ? "Fine tuning" : "Receiving";
    stEl.className = !st?.connected ? "off" : st.transmitting ? "send" : st.kind ? "search" : "";
    const bar = bandBar(i, hz);
    if ($("band").innerHTML !== bar) $("band").innerHTML = bar;
    const line = lineText();
    if ($("line").textContent !== line) $("line").textContent = line;
    $("line").classList.toggle("err", !!note && noteErr);
}

// ── Polling ──────────────────────────────────────────────────────────────
async function poll() {
    try {
        const r = await fetch("/api/ssbtiles/status", { cache: "no-store" });
        if (r.ok) {
            const prevBand = band();
            st = await r.json();
            if (prevKind && !st.kind && st.stoppedBy && STOPPED_BY[st.stoppedBy]) { note = STOPPED_BY[st.stoppedBy]; noteErr = false; }
            prevKind = st.kind;
            if (band() !== prevBand) { page = 0; await loadSpots(); }
            draw();
        }
    } catch { /* YWC restarting: try again next time */ }
}

async function loadSpots() {
    try {
        const r = await fetch("/api/dxcluster/spots", { cache: "no-store" });
        if (r.ok) spots = voiceSpots(await r.json(), info(), Date.now());
    } catch { /* keep the last list */ }
}

$("grid").addEventListener("click", async e => {
    const t = e.target.closest("button");
    // Stop is never held up behind another click.
    if (!t || (busy && t.id !== "stop")) return;
    note = ""; noteErr = false;
    busy = true;
    try { await onClick(t.id); } finally { busy = false; draw(); }
});

loadFromBackend({ "S-Meter": ["SMETER", "SMETER_LABELS"] });
draw();
await poll();
await loadSpots();
draw();
setInterval(poll, 500);
setInterval(async () => { await loadSpots(); draw(); }, 15000);
