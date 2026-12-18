// Radio Web Control - Spot Map page
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.
//
// Who hears me, and who I hear, on a map and in a list, live from PSK Reporter.
// Made for a second monitor: the page is one window, the map on the left and
// the best DX, the band panel and the spot list on the right with a grip
// between them; each can be hidden. Clicking a band shows only that band
// everywhere. A UTC clock sits in the top bar, and the grey line (the night
// side of the Earth) is shaded on the map. Each spot's path from home is a
// great circle, the short way or the long way round (Path, remembered).
//
//   Live spots: the PSK Reporter MQTT feed (mqtt.pskreporter.info, run by
//   Tom Fanning M0LTE), pushed within seconds of PSK Reporter getting them.
//   Programs such as WSJT-X upload about every 5 minutes, so a spot can be
//   that late; that is normal.
//
//   History: the feed has none, so at start-up the page asks PSK Reporter's
//   query API for the last 24 hours. It allows about one query per 5 minutes
//   from one address: "heard me" straight away, "I heard" 5.5 minutes later.
//
//   Reverse Beacon Network: CW and RTTY receivers that heard the operator
//   call CQ. The app keeps the connection; the page polls it (rbnUrl). Off
//   until the RBN button is pressed, and the same in every browser.
//
// The callsign and grid come from the app (stationUrl: the WSJT-X/WS Status
// the app hears over UDP), so there is nothing to set up. Without WSJT-X the
// page asks once and remembers the answer in this browser. ?call= and ?grid=
// in the address win over both.
//
// The page needs window.L (Leaflet) and window.mqtt (mqtt.js), loaded by the
// app's page from its own wwwroot/lib, and an empty element to draw into.

import {
    KINDS, STATES, STATE_LABEL, spotState, SpotStore, gridToLatLon, spotLatLon, countryFor, isCallsign, topicsFor, topicCall, classifyMqtt,
    fromReceptionReport, listRows, utcHhmm, formatDistance, bestDx, utcHhmmss, nightPolygon, subsolarPoint, greatCirclePath, longPathKm, distanceKm, newestSecs, dotScale,
    fromRbn, rbnHeardText, rbnStations, rbnStationsText,
} from './spot-data.js';
import { decodeRegions, decodeCountries, decodeLakes, borderLines, gridFor, locatorAt } from './map-overlays.js';
import { BASE_MAPS, DEFAULT_MAP, SEA_COLOUR, COUNTRY_COLOURS, baseMap, tileUrl, thumbUrl } from './base-maps.js';
import { createGlobe, globeSupported } from './globe-view.js';
import { bearingDeg, compassPoint } from '../callsign/callsign-data.js';
import { addSpotMapPanels } from './spot-map-panels.js';

// Spot colours, changeable on the page (Colours). The standard set stays apart
// for normal sight and for red-green and blue-yellow colour blindness: the
// closest pair is 11 (OKLab x100) under protan, deutan and tritan simulation,
// against 8 wanted. Each spot's state is in its tooltip and the list as words
// too, so nothing depends on colour alone.
const DEFAULT_COLOURS = {
    heardMe: '#ff6b3d', iHeard: '#2f80ff',
    cq: '#ffe14d', you: '#ffffff', qso: '#6f747c', fin: '#5ee6d0', rbn: '#b4a5ff',
};
const COLOURS = { ...DEFAULT_COLOURS };
// Short tags for the list, where width is tight. The tooltip has the full words.
const STATE_SHORT = { cq: 'CQ', you: 'You', qso: 'QSO', fin: '73' };
const STATE_HELP = {
    cq: 'calling CQ or QRZ: free to call',
    you: 'calling you',
    qso: 'in a QSO with someone else: wait for its 73',
    fin: 'has just sent RR73, RRR or 73: free to call',
};
const KIND_LABEL = { heardMe: 'Heard me', iHeard: 'I heard' };
const WINDOWS = [[300, '5 minutes'], [600, '10 minutes'], [900, '15 minutes'], [1800, '30 minutes'],
                 [3600, '1 hour'], [10800, '3 hours'], [21600, '6 hours'], [86400, '24 hours']];
const FRESH_SECS = 180;          // spots from the last 3 minutes are drawn bigger
const HISTORY_GAP_MS = 5.5 * 60 * 1000;
// World always shows this much: 80 N clears all of Svalbard (Longyearbyen 78 N, Ny-Alesund 79 N),
// 57 S Cape Horn and South Georgia.
const WORLD_NORTH = 80, WORLD_SOUTH = -57;
// The map repeats sideways, so spots go on the copies either side too.
const COPIES = [-360, 0, 360];
const STATION_POLL_MS = 15000;
// How often the app's WSJT-X decodes are fetched for the instant "I heard".
const HEARD_POLL_MS = 3000;
const RBN_POLL_MS = 5000;
const RBN_STATIONS_POLL_MS = 10000;
const GREY_LINE_MS = 60000;      // the grey line moves a quarter of a degree a minute
const KEY = 'spotmap.';

const CSS = `
.sm-root { position: fixed; inset: 0; display: flex; flex-direction: column; background: #111; color: #eee;
  font: 14px/1.4 "Segoe UI", system-ui, sans-serif; }
.sm-bar { flex: 0 0 auto; display: flex; flex-wrap: wrap; align-items: center; gap: 6px 16px; padding: 6px 12px;
  background: #1b1d22; border-bottom: 1px solid #333; }
.sm-bar h1 { font-size: 17px; margin: 0; font-weight: 600; }
.sm-clock { font-size: 20px; font-weight: 600; font-variant-numeric: tabular-nums; letter-spacing: .5px; color: #fff; }
.sm-clock small { font-size: 12px; font-weight: 400; color: #9aa; margin-left: 4px; letter-spacing: 0; }
.sm-bar select, .sm-bar button { background: #26292f; color: #eee; border: 1px solid #555; border-radius: 4px;
  font: inherit; padding: 2px 6px; }
.sm-bar button { cursor: pointer; }
.sm-bar button[aria-pressed="true"] { background: #2d4f6e; border-color: #3db4ff; }
.sm-maplabel { pointer-events: none; }
.sm-maplabel span { position: absolute; transform: translate(-50%, -50%); white-space: nowrap;
    font: 600 11px system-ui, sans-serif; text-shadow: 0 0 3px #000, 0 0 3px #000, 0 0 2px #000; }
.sm-region span { color: #c3cad6; letter-spacing: .03em; }
.sm-country span { font-size: 12px; }
.sm-grid span { color: #c9bfff; font-size: 12px; }
.sm-grid2 span { font-size: 16px; opacity: .75; }
/* On a pale map the names are dark with a white edge. */
.sm-onlight .sm-maplabel span { text-shadow: 0 0 3px #fff, 0 0 3px #fff, 0 0 2px #fff; }
.sm-onlight .sm-region span, .sm-onlight .sm-country span { color: #20242c; }
.sm-onlight .sm-grid span { color: #4326b8; }
.sm-onlight .sm-grid2 span, .sm-onphoto .sm-grid2 span { opacity: 1; }
.sm-bar a { color: #8bd; }
.sm-dot { display: inline-block; width: 11px; height: 11px; border-radius: 50%; margin-right: 5px; vertical-align: -1px; }
.sm-dot.sm-approx { background: transparent !important; border: 2px dashed currentColor; width: 7px; height: 7px; }
.sm-muted { color: #9aa; font-size: 12px; }
.sm-status b { color: #6f6; font-weight: 600; }
.sm-body { flex: 1 1 auto; min-height: 0; display: flex; }
.sm-map { flex: 1 1 auto; min-width: 0; position: relative; background: #111; }
.sm-grip { flex: 0 0 6px; cursor: col-resize; background: #2a2d33; touch-action: none; }
.sm-grip:hover, .sm-grip.sm-dragging { background: #3db4ff; }
.sm-side { flex: 0 0 auto; width: 420px; min-width: 200px; display: flex; flex-direction: column; background: #16181c; }
.sm-list { flex: 1 1 auto; min-height: 0; overflow: auto; }
/* No shrinking: a long spot list would squeeze the band panel to nothing. */
.sm-bands { flex: 0 0 auto; max-height: 45%; overflow: auto; border-bottom: 1px solid #444; }
.sm-side.sm-nolist .sm-bands { max-height: none; flex: 1 1 auto; border-bottom: 0; }
.sm-best { flex: 0 0 auto; border-bottom: 1px solid #444; }
.sm-side[hidden], .sm-list[hidden], .sm-bands[hidden], .sm-best[hidden], .sm-grip[hidden] { display: none; }
.sm-bestrow { display: grid; grid-template-columns: 5.6em 1fr auto auto; gap: 0 10px; align-items: baseline; width: 100%;
  padding: 4px 8px; background: none; color: #eee; border: 0; border-bottom: 1px solid #23262b; font: inherit;
  text-align: left; cursor: pointer; font-variant-numeric: tabular-nums; }
.sm-bestrow:hover { background: #24303d; }
.sm-bestrow:focus-visible { outline: 2px solid #3db4ff; outline-offset: -2px; }
.sm-bestrow:disabled { cursor: default; background: none; }
.sm-bestrow .sm-bcall { font-weight: 600; font-size: 15px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
.sm-bestrow .sm-bkm { font-weight: 600; text-align: right; }
.sm-bestrow .sm-muted { white-space: nowrap; }
.sm-sun { color: #ffd23d; font-size: 22px; line-height: 22px; text-align: center; text-shadow: 0 0 6px #000; }
.sm-bands-head { position: sticky; top: 0; z-index: 1; display: flex; align-items: center; gap: 8px; padding: 5px 8px;
  background: #22252b; border-bottom: 1px solid #444; font-weight: 600; }
.sm-bands-head .sm-muted { font-weight: 400; flex: 1 1 auto; }
.sm-bands-head button { background: #26292f; color: #eee; border: 1px solid #555; border-radius: 4px; font: inherit;
  font-weight: 400; font-size: 12px; padding: 1px 6px; cursor: pointer; }
.sm-bands-head button[hidden] { display: none; }
.sm-bands table { width: 100%; border-collapse: collapse; font-variant-numeric: tabular-nums; }
.sm-bands th { text-align: left; font-weight: 400; color: #9aa; font-size: 12px; padding: 3px 8px 1px; }
.sm-bands td { padding: 3px 8px; border-bottom: 1px solid #23262b; white-space: nowrap; }
.sm-bands td:first-child { width: 4.5em; font-weight: 600; }
.sm-bands tbody tr { cursor: pointer; }
.sm-bands tbody tr:hover { background: #24303d; }
.sm-bands tbody tr[aria-pressed="true"] { background: #2d4f6e; }
.sm-bands tbody tr:focus-visible { outline: 2px solid #3db4ff; outline-offset: -2px; }
.sm-bcell { display: flex; align-items: center; gap: 6px; }
.sm-track { flex: 1 1 auto; height: 8px; }
.sm-bfill { display: block; height: 100%; min-width: 2px; border-radius: 0 4px 4px 0; }
.sm-count { flex: 0 0 2.6em; text-align: right; color: #eee; }
.sm-dim { opacity: .35; }
.sm-list table { width: 100%; border-collapse: collapse; font-variant-numeric: tabular-nums; }
.sm-list th { position: sticky; top: 0; background: #22252b; text-align: left; font-weight: 600; padding: 5px 8px;
  cursor: pointer; user-select: none; white-space: nowrap; border-bottom: 1px solid #444; }
.sm-list th[aria-sort="ascending"]::after { content: " \\25B2"; font-size: 10px; }
.sm-list th[aria-sort="descending"]::after { content: " \\25BC"; font-size: 10px; }
.sm-list td { padding: 3px 8px; border-bottom: 1px solid #23262b; white-space: nowrap; }
.sm-list td.sm-num, .sm-list th.sm-num { text-align: right; }
.sm-list tbody tr { cursor: pointer; }
.sm-list tbody tr:hover { background: #24303d; }
.sm-list tbody tr.sm-fresh td { font-weight: 600; color: #fff; }
.sm-list tbody tr.sm-old td { color: #aab; }
.sm-empty { padding: 14px; color: #9aa; }
.sm-nospots { position: absolute; top: 12px; left: 50%; transform: translateX(-50%); z-index: 600;
  width: max-content; max-width: min(760px, calc(100% - 120px)); padding: 10px 14px; border: 1px solid #555;
  border-radius: 6px; background: rgba(22, 24, 28, .93); color: #eee; font-size: 14px; line-height: 1.45; }
.sm-nospots[hidden] { display: none; }
.sm-nospots-x { float: right; margin: -6px -8px 4px 10px; padding: 0 6px; border: 0; background: none;
  color: #ccc; font-size: 22px; line-height: 1; cursor: pointer; }
.sm-nospots-x:hover, .sm-nospots-x:focus-visible { color: #fff; }
.sm-colours { position: absolute; top: 12px; right: 12px; z-index: 700; background: #1d1f23; color: #eee;
  border: 1px solid #555; border-radius: 6px; padding: 10px 12px; font-size: 13px; max-width: 290px; }
.sm-colours[hidden], .sm-colours [hidden] { display: none; }
.sm-colours h2 { font-size: 14px; margin: 0 0 6px; }
.sm-colours label { display: flex; align-items: center; gap: 8px; margin: 4px 0; }
.sm-colours input[type=color] { width: 34px; height: 22px; padding: 0; border: 1px solid #555; background: none; cursor: pointer; }
.sm-colours button { background: #26292f; color: #eee; border: 1px solid #555; border-radius: 4px; padding: 3px 8px; cursor: pointer; margin-top: 6px; }
.sm-colours p { margin: 6px 0 0; color: #aaa; font-size: 12px; }
.sm-bar button.sm-mapsbtn { border-color: #3db4ff; font-weight: 600; }
.sm-maps { position: absolute; top: 12px; right: 12px; z-index: 710; background: #1d1f23; color: #eee; box-sizing: border-box;
  border: 1px solid #555; border-radius: 6px; padding: 10px 12px; width: 330px; max-width: calc(100% - 24px);
  max-height: calc(100% - 24px); overflow: auto; box-shadow: 0 4px 18px rgba(0,0,0,.6); }
.sm-maps[hidden] { display: none; }
.sm-maps-head { display: flex; align-items: center; justify-content: space-between; margin-bottom: 8px; }
.sm-maps h2 { font-size: 16px; margin: 0; }
.sm-maps button { background: #26292f; color: #eee; border: 1px solid #555; border-radius: 4px; font: inherit; padding: 3px 10px; cursor: pointer; }
.sm-maps-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 8px; }
.sm-maps .sm-mapitem { padding: 4px 4px 5px; border: 2px solid #444; border-radius: 6px; font-size: 16px; font-weight: 600; }
.sm-maps .sm-mapitem:hover { border-color: #9aa; }
.sm-maps .sm-mapitem[aria-pressed="true"] { border-color: #3db4ff; background: #2d4f6e; }
.sm-maps button:focus-visible { outline: 2px solid #fff; outline-offset: 1px; }
.sm-mapitem canvas, .sm-mapitem img { display: block; width: 100%; aspect-ratio: 3 / 2; object-fit: cover; object-position: 50% 38%;
  border-radius: 3px; margin-bottom: 4px; background: #333; }
.sm-states { display: inline-flex; flex-wrap: wrap; gap: 4px 10px; }
.sm-states[hidden] { display: none; }
.sm-state { font-size: 11px; color: #aaa; margin-left: 5px; }
.sm-pop p { margin: 4px 0; }
.sm-pop button { background: #2d4f6e; color: #fff; border: 1px solid #3db4ff; border-radius: 4px; padding: 4px 10px; cursor: pointer; font-size: 13px; }
.sm-pop button:disabled { opacity: 0.6; cursor: default; }
.sm-pop .sm-popnote { color: #666; font-size: 11px; max-width: 240px; }
.sm-pop .sm-turn button { margin: 2px 4px 2px 0; }
.sm-globe { position: absolute; inset: 0; z-index: 450; background: #04060d; }
.sm-globe[hidden], .sm-globe [hidden] { display: none; }
.sm-globe canvas { position: absolute; inset: 0; width: 100%; height: 100%; }
.sm-gtop { cursor: grab; touch-action: none; }
.sm-gtop:active { cursor: grabbing; }
.sm-gtop:focus-visible { outline: 2px solid #3db4ff; outline-offset: -2px; }
.sm-globeon .leaflet-control-zoom { display: none; }
.sm-gzoom { position: absolute; top: 12px; left: 12px; display: flex; flex-direction: column; }
.sm-gzoom button { width: 32px; height: 32px; border: 1px solid #999; background: #fff; color: #000; font: 700 20px/1 system-ui; cursor: pointer; }
.sm-gzoom button:first-child { border-radius: 4px 4px 0 0; border-bottom: 0; }
.sm-gzoom button:last-child { border-radius: 0 0 4px 4px; }
.sm-gtip, .sm-gpop { position: absolute; background: #fff; color: #222; font: 12px/1.5 system-ui, sans-serif; box-shadow: 0 1px 6px rgba(0,0,0,.5); }
.sm-gtip { padding: 5px 8px; border-radius: 3px; pointer-events: none; white-space: nowrap; }
.sm-gpop { padding: 10px 26px 10px 14px; border-radius: 10px; max-width: 280px; font-size: 13px; }
.sm-gclose { position: absolute; top: 2px; right: 4px; border: 0; background: none; color: #555; font-size: 18px; cursor: pointer; }
.sm-credit { position: absolute; bottom: 18px; left: 10px; z-index: 500; color: #889; font-size: 12px;
  background: rgba(17,17,17,.6); padding: 1px 4px; border-radius: 3px; pointer-events: none; }
.sm-setup { position: fixed; inset: 0; z-index: 2000; background: rgba(0,0,0,.75); display: flex;
  align-items: center; justify-content: center; }
.sm-setup[hidden] { display: none; }
.sm-setup form { background: #1c1c1c; border: 1px solid #444; border-radius: 8px; padding: 20px 24px; max-width: 440px; }
.sm-setup h2 { margin: 0 0 8px; font-size: 20px; }
.sm-setup label { display: block; margin: 10px 0; }
.sm-setup input { width: 100%; box-sizing: border-box; padding: 6px 8px; font-size: 16px; text-transform: uppercase;
  background: #111; color: #fff; border: 1px solid #555; border-radius: 4px; }
.sm-setup input::placeholder { text-transform: none; }
.sm-setup button { margin-top: 6px; padding: 7px 16px; font-size: 15px; background: #3db4ff; color: #000;
  border: 0; border-radius: 4px; cursor: pointer; }
.sm-setup .sm-error { color: #ff8a80; min-height: 1.2em; margin: 4px 0 0; }
@media (max-width: 760px) {
  .sm-body { flex-direction: column; }
  .sm-grip { display: none; }
  .sm-side { width: auto !important; height: 40%; flex: 0 0 40%; }
}`;

const esc = s => String(s ?? '').replace(/[&<>"']/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[c]);

function load(name, fallback) {
    try { const v = localStorage.getItem(KEY + name); return v === null ? fallback : JSON.parse(v); } catch { return fallback; }
}
function save(name, value) {
    try { localStorage.setItem(KEY + name, JSON.stringify(value)); } catch { /* private mode: not remembered */ }
}

function ago(secs) {
    const d = Math.max(0, Date.now() / 1000 - secs);
    if (d < 90) return 'just now';
    if (d < 3600) return Math.round(d / 60) + ' min ago';
    return (d / 3600).toFixed(1) + ' h ago';
}

async function fetchStation(url) {
    if (!url) return null;
    try {
        const r = await fetch(url, { cache: 'no-store' });
        if (!r.ok) return null;
        const j = await r.json();
        const call = String(j.call ?? '').trim().toUpperCase();
        return isCallsign(call) ? { call, grid: String(j.grid ?? '').trim().toUpperCase() } : null;
    } catch { return null; }
}

/**
 * Draws the Spot Map into root.
 * options.app      short app name for the MQTT client id ('ywc', 'iwc')
 * options.stationUrl  GET endpoint returning { call, grid } from WSJT-X, or ''
 * options.programName what to call the station source in messages ('WSJT-X')
 * options.heardUrl    GET endpoint returning { connected, seq, items } of the
 *                     stations WSJT-X decoded since ?since=seq, or ''. With it,
 *                     "I heard" appears straight away instead of waiting for
 *                     PSK Reporter, which gets WSJT-X's reports in batches.
 * options.rbnUrl      GET (?call=&since=) and PUT { enabled, callsign } endpoint
 *                     for who heard the operator on the Reverse Beacon
 *                     Network, or ''.
 * options.rbnStationsUrl  GET and PUT { enabled, callsign } endpoint for the
 *                     stations calling CQ that the Reverse Beacon Network
 *                     hears, or ''.
 * options.tune        async (hz, mode) => bool that puts VFO A on a frequency,
 *                     or null: the button in an RBN station's popup.
 * options.rotatorApi  the app's rotator API ('/api/rotator'), or ''. Once a
 *                     rotator port is set up, a click on a station, or on
 *                     any empty part of the map, gives Turn rotator buttons;
 *                     it only turns when one is pressed.
 */
export async function startSpotMap(root, { app = 'rwc', stationUrl = '', programName = 'WSJT-X', heardUrl = '', callUrl = '', rotatorApi = '', propagationUrl = '', lookupUrl = '', rotatorSetupUrl = '', rbnUrl = '', rbnStationsUrl = '', tune = null } = {}) {
    const L = window.L, mqtt = window.mqtt;
    for (const [k, v] of Object.entries(load('colours', {}) || {})) {
        if (k in DEFAULT_COLOURS && /^#[0-9a-f]{6}$/i.test(String(v))) COLOURS[k] = v;
    }
    const style = document.createElement('style');
    style.textContent = CSS;
    document.head.append(style);

    root.className = 'sm-root';
    root.innerHTML = `
      <div class="sm-bar">
        <h1 data-sm="title">Spot Map</h1>
        <span class="sm-clock" data-sm="clock" title="Time now, UTC"></span>
        <span><span class="sm-dot" data-col="heardMe"></span>Heard me: <b data-sm="nheardMe">0</b></span>
        <span><span class="sm-dot" data-col="iHeard"></span>I heard: <b data-sm="niHeard">0</b></span>
        <span class="sm-states" data-sm="states" hidden title="What each station you decoded was doing in its last message, for 2 minutes after it">
          ${STATES.map(st => `<span title="${esc(STATE_LABEL[st])}: ${esc(STATE_HELP[st])}"><span class="sm-dot" data-col="${st}"></span>${esc(STATE_LABEL[st])}</span>`).join('')}
        </span>
        <label>Show <select data-sm="kinds" aria-label="Which spots to show">
          <option value="both">Both</option><option value="heardMe">Heard me</option><option value="iHeard">I heard</option>
        </select></label>
        <label>Last <select data-sm="window" aria-label="How far back to show">
          ${WINDOWS.map(([v, t]) => `<option value="${v}">${t}</option>`).join('')}
        </select></label>
        <label title="Draw each spot's path the short way round the Earth, or the long way. PSK Reporter doesn't say which way a signal went: pick the one you think it took.">Path <select data-sm="path" aria-label="Short path or long path">
          <option value="short">Short</option><option value="long">Long</option>
        </select></label>
        <label title="Newest: lines only to stations you decoded in the last 45 seconds, and to PSK Reporter spots from the last 3 minutes. Older ones are small dots. All: a line to every station.">Lines <select data-sm="lines" aria-label="Which spots get a line">
          <option value="new">Newest</option><option value="all">All</option>
        </select></label>
        <label><select data-sm="units" aria-label="Distance units"><option value="km">km</option><option value="mi">miles</option></select></label>
        <button type="button" class="sm-mapsbtn" data-sm="mapsBtn" aria-expanded="false" aria-controls="sm-maps" title="Choose the map drawn behind the spots">Maps: <span data-sm="mapName"></span> \u25BE</button>
        <button type="button" data-sm="worldBtn" aria-pressed="false" title="Fit one whole world across the window, centred on you. Lit while the whole world is showing; pan or zoom and it goes out.">World</button>
        <button type="button" data-sm="globeBtn" aria-pressed="false" title="Show the chosen map as a globe. Drag it to turn it, and use the wheel to zoom. World brings it back to you.">Globe</button>
        <button type="button" data-sm="greyBtn" aria-pressed="true" title="Show or hide the grey line: the night side of the Earth, shaded">Grey line</button>
        <button type="button" data-sm="statesBtn" aria-pressed="true" title="Show or hide state and province borders and names (USA, Canada, Australia and other big countries) when zoomed in">States</button>
        <button type="button" data-sm="gridBtn" aria-pressed="false" title="Show or hide Maidenhead grid squares: fields zoomed out, squares and then subsquares as you zoom in">Grid</button>
        <button type="button" data-sm="bestBtn" aria-pressed="true" title="Show or hide the furthest station each way">Best DX</button>
        <button type="button" data-sm="bandsBtn" aria-pressed="true" title="Show or hide the stations per band">Bands</button>
        <button type="button" data-sm="listBtn" aria-pressed="true" title="Show or hide the spot list">List</button>
        <button type="button" data-sm="coloursBtn" aria-pressed="false" aria-controls="sm-colours" title="Change the spot colours">Colours</button>
        <button type="button" data-sm="rbnBtn" aria-pressed="false" hidden title="Also show the Reverse Beacon Network's automatic receivers that hear you calling CQ on CW or RTTY. The app logs in to the network with your callsign.">RBN: heard me</button>
        <button type="button" data-sm="rbnStBtn" aria-pressed="false" hidden title="Also show stations calling CQ on CW or RTTY, as heard by the Reverse Beacon Network's automatic receivers. Click one to tune to it. They are the same stations as RBN spots in the DX Spots list, with the filters set there. The app logs in to the network with your callsign.">RBN stations</button>
        <span class="sm-status sm-muted" data-sm="live">Live feed: connecting…</span>
        <span class="sm-muted" data-sm="rbn" role="status" hidden></span>
        <span class="sm-muted" data-sm="rbnSt" hidden><span class="sm-dot" data-col="rbn"></span><span data-sm="rbnStText"></span></span>
        <span class="sm-muted" data-sm="history"></span>
        <span class="sm-muted"><span data-sm="source"></span> <a href="#" data-sm="change">Change callsign</a></span>
      </div>
      <div class="sm-body">
        <div class="sm-map" data-sm="map">
          <div class="sm-globe" data-sm="globe" hidden></div>
          <div class="sm-nospots" data-sm="nospots" role="status" hidden></div>
          <div class="sm-maps" data-sm="maps" id="sm-maps" role="dialog" aria-label="Choose a map" hidden>
            <div class="sm-maps-head"><h2>Choose a map</h2><button type="button" data-sm="mapsClose">Close</button></div>
            <div class="sm-maps-grid">
              ${BASE_MAPS.map(m => `<button type="button" class="sm-mapitem" data-map="${m.id}" aria-pressed="false">${m.countries ? '<canvas width="256" height="256" aria-hidden="true"></canvas>' : `<img alt="" data-src="${esc(thumbUrl(m))}">`}${esc(m.name)}</button>`).join('')}
            </div>
          </div>
          <div class="sm-colours" data-sm="colours" id="sm-colours" role="dialog" aria-label="Spot colours" hidden>
            <h2>Spot colours</h2>
            <label><input type="color" data-colour="heardMe"> Heard me</label>
            <label><input type="color" data-colour="iHeard"> I heard</label>
            <label data-sm="rbnColour" hidden><input type="color" data-colour="rbn"> RBN stations</label>
            <div data-sm="stateColours">
              ${STATES.map(st => `<label><input type="color" data-colour="${st}"> ${esc(STATE_LABEL[st])}</label>`).join('')}
              <p data-sm="stateColoursNote" hidden>These four come from WSJT-X's decodes. They show on the map when the callsign is from WSJT-X: start it, then reload this page.</p>
            </div>
            <button type="button" data-sm="coloursReset">Standard colours</button>
            <button type="button" data-sm="coloursClose">Close</button>
            <p>The standard colours stay apart for red-green and blue-yellow colour blindness. Saved in this browser.</p>
          </div>
          <div class="sm-credit">Data from PSK Reporter by Philip Gladstone. Live spots from mqtt.pskreporter.info by Tom Fanning M0LTE.<span data-sm="rbnCredit" hidden> CW and RTTY reports from the Reverse Beacon Network.</span></div>
        </div>
        <div class="sm-grip" data-sm="grip" role="separator" aria-orientation="vertical" aria-label="Drag to resize the side panel" tabindex="0"></div>
        <div class="sm-side" data-sm="side">
        <div class="sm-best" data-sm="best" aria-label="Best DX">
          <div class="sm-bands-head">Best DX <span class="sm-muted" data-sm="bestNote"></span></div>
          <div data-sm="bestRows"></div>
        </div>
        <div class="sm-bands" data-sm="bands" aria-label="Stations per band">
          <div class="sm-bands-head">Bands <span class="sm-muted" data-sm="bandsNote"></span>
            <button type="button" data-sm="allBands" hidden>All bands</button></div>
          <table>
            <thead><tr><th scope="col">Band</th>
              <th scope="col"><span class="sm-dot" data-col="heardMe"></span>Heard me</th>
              <th scope="col"><span class="sm-dot" data-col="iHeard"></span>I heard</th></tr></thead>
            <tbody data-sm="bandRows"></tbody>
          </table>
          <div class="sm-empty" data-sm="bandsEmpty">No spots yet.</div>
        </div>
        <div class="sm-list" data-sm="list" aria-label="Spot list">
          <table>
            <thead><tr>
              <th data-sort="call" scope="col">Who</th>
              <th data-sort="band" scope="col">Band</th>
              <th data-sort="snr" scope="col" class="sm-num">SNR</th>
              <th data-sort="distance" scope="col" class="sm-num">Distance</th>
              <th data-sort="time" scope="col" class="sm-num">Time UTC</th>
            </tr></thead>
            <tbody data-sm="rows"></tbody>
          </table>
          <div class="sm-empty" data-sm="empty">No spots yet.</div>
        </div>
        </div>
      </div>
      <div class="sm-setup" data-sm="setup" hidden>
        <form data-sm="setupForm">
          <h2>Where have I been heard?</h2>
          <p>A live map of who hears you, and who you hear, on FT8, FT4, CW, RTTY and more, from PSK Reporter.
             Your program (WSJT-X, WS, JTDX, fldigi…) needs PSK Reporter spotting turned on.</p>
          <p class="sm-muted">With ${esc(programName)} running, the callsign and grid are filled in by themselves.</p>
          <label>Your callsign<br><input data-sm="setupCall" required autocomplete="off" spellcheck="false" placeholder="e.g. MM5AGM"></label>
          <label>Your grid square (optional)<br><input data-sm="setupGrid" autocomplete="off" spellcheck="false" placeholder="e.g. IO85" maxlength="6"></label>
          <button type="submit">Show my map</button>
          <p class="sm-error" data-sm="setupError" role="alert"></p>
          <p class="sm-muted">Saved in this browser only. Nothing is sent anywhere except to PSK Reporter${rbnUrl ? ' and, if you switch on RBN, the Reverse Beacon Network' : ''}.</p>
        </form>
      </div>`;
    const $ = name => root.querySelector(`[data-sm="${name}"]`);
    // ---- Colours ----
    const paintColours = () => {
        for (const el of root.querySelectorAll('[data-col]')) el.style.background = COLOURS[el.dataset.col];
        for (const el of root.querySelectorAll('[data-colour]')) el.value = COLOURS[el.dataset.colour];
    };
    paintColours();
    let redraw = () => {};   // draw() once the map is up
    let showMaps = () => {};   // set once the map is up
    const showColours = on => { if (on) showMaps(false); $('colours').hidden = !on; $('coloursBtn').setAttribute('aria-pressed', String(on)); };
    $('coloursBtn').addEventListener('click', () => showColours($('colours').hidden));
    // The Colours and Maps boxes sit inside the map's element, so without this their key
    // presses reach Leaflet: Enter counts as a click on the map (beam heading
    // popup), arrows pan and +/- zoom. Their clicks and drags would too.
    for (const t of ['keydown', 'keypress', 'keyup', 'pointerdown', 'mousedown', 'touchstart', 'wheel', 'click', 'dblclick', 'contextmenu']) {
        $('colours').addEventListener(t, ev => ev.stopPropagation());
        $('maps').addEventListener(t, ev => ev.stopPropagation());
    }
    // Propagation and Callsign Lookup: panels over the map, each of which
    // can pop out to a window of its own (spot-map-panels.js, 2026-12-04).
    const panels = addSpotMapPanels({
        bar: root.querySelector('.sm-bar'),
        after: $('coloursBtn'),
        area: $('map'),
        pages: [
            { key: 'prop', label: 'Propagation', name: 'spotmap-propagation', url: propagationUrl,
              title: 'Solar flux, K index and band conditions from N0NBH (hamqsl.com)', size: { width: 460, height: 560 } },
            { key: 'lookup', label: 'Lookup', name: 'spotmap-lookup', url: lookupUrl,
              title: 'Callsign Lookup: name, QTH, grid, distance and beam heading for a callsign', size: { width: 460, height: 600 } },
        ],
    });
    // Rotator setup: the COM port is on the Settings page's Rotator tab.
    if (rotatorSetupUrl) {
        // A button like its neighbours, which opens Settings in a window of its own.
        const a = document.createElement('button');
        a.type = 'button';
        a.dataset.sm = 'rotatorSetup';
        a.textContent = 'Rotator setup';
        a.addEventListener('click', () => window.open(rotatorSetupUrl, 'rwc-settings-rotator'));
        a.title = 'Set up the rotator: COM port and baud rate, in Settings. Once it is set up, click a station or the map for Turn rotator buttons';
        ($('lookupBtn') || $('propBtn') || $('coloursBtn')).after(a);
    }
    $('coloursClose').addEventListener('click', () => showColours(false));
    $('colours').addEventListener('input', e => {
        const k = e.target.dataset?.colour;
        if (!k) return;
        COLOURS[k] = e.target.value;
        save('colours', Object.fromEntries(Object.entries(COLOURS).filter(([c, v]) => v !== DEFAULT_COLOURS[c])));
        paintColours();
        redraw();
    });
    $('coloursReset').addEventListener('click', () => {
        Object.assign(COLOURS, DEFAULT_COLOURS);
        save('colours', {});
        paintColours();
        redraw();
    });

    // ---- Settings remembered in this browser ----
    const windowSel = $('window');
    windowSel.value = String(load('window', 86400));
    if (!windowSel.value) windowSel.value = '86400';
    const kindsSel = $('kinds');
    kindsSel.value = load('kinds', 'both');
    if (!kindsSel.value) kindsSel.value = 'both';
    const unitsSel = $('units');
    unitsSel.value = load('units', 'km') === 'mi' ? 'mi' : 'km';
    const pathSel = $('path');
    pathSel.value = load('path', 'short') === 'long' ? 'long' : 'short';
    const linesSel = $('lines');
    linesSel.value = load('lines', 'new') === 'all' ? 'all' : 'new';
    let sort = load('sort', { key: 'time', desc: true });
    const list = $('list'), grip = $('grip'), listBtn = $('listBtn');
    const side = $('side'), bands = $('bands'), bandsBtn = $('bandsBtn');
    const best = $('best'), bestBtn = $('bestBtn'), greyBtn = $('greyBtn');
    side.style.width = Math.max(200, Number(load('listWidth', 420)) || 420) + 'px';
    // The side panel holds the best DX and the band panel above the spot list; it goes only when all are hidden.
    const layoutSide = () => {
        list.hidden = listBtn.getAttribute('aria-pressed') !== 'true';
        bands.hidden = bandsBtn.getAttribute('aria-pressed') !== 'true';
        best.hidden = bestBtn.getAttribute('aria-pressed') !== 'true';
        side.hidden = grip.hidden = list.hidden && bands.hidden && best.hidden;
        side.classList.toggle('sm-nolist', list.hidden);
        map?.invalidateSize();
    };
    const showList = on => { listBtn.setAttribute('aria-pressed', String(on)); save('listShown', on); layoutSide(); };
    const showBands = on => { bandsBtn.setAttribute('aria-pressed', String(on)); save('bandsShown', on); layoutSide(); };
    const showBest = on => { bestBtn.setAttribute('aria-pressed', String(on)); save('bestShown', on); layoutSide(); };

    // ---- UTC clock: runs from the start, even before there is a callsign ----
    const clock = $('clock');
    const tick = () => { clock.innerHTML = `${utcHhmmss(Date.now() / 1000)}<small>UTC</small>`; };
    tick();
    // Lined up on the second, so it turns over with the PC's clock.
    setTimeout(() => { tick(); setInterval(tick, 1000); }, 1000 - Date.now() % 1000);
    // A band picked in the band panel: the map, the list and the counts show only it. Not remembered.
    let bandFilter = '';

    // ---- Who the operator is ----
    const params = new URLSearchParams(location.search);
    const saved = load('station', {}) || {};
    let station = null, source = '';
    if (isCallsign(params.get('call'))) {
        station = { call: params.get('call').trim().toUpperCase(), grid: (params.get('grid') || '').trim().toUpperCase() };
        source = 'from the address';
    } else {
        const fromApp = await fetchStation(stationUrl);
        if (fromApp) { station = fromApp; source = `from ${programName}`; }
        else if (isCallsign(saved.call)) { station = { call: saved.call, grid: saved.grid || '' }; source = 'typed in'; }
    }

    const setup = $('setup');
    const showSetup = () => {
        $('setupCall').value = station?.call ?? saved.call ?? '';
        $('setupGrid').value = station?.grid ?? saved.grid ?? '';
        setup.hidden = false;
        $('setupCall').focus();
    };
    $('setupForm').addEventListener('submit', e => {
        e.preventDefault();
        const call = $('setupCall').value.trim().toUpperCase().replace(/\s+/g, '');
        const grid = $('setupGrid').value.trim().toUpperCase();
        if (!isCallsign(call)) { $('setupError').textContent = 'Please enter a valid callsign.'; return; }
        if (grid && !gridToLatLon(grid)) { $('setupError').textContent = 'That grid square doesn\'t look right (e.g. IO85 or IO85cx).'; return; }
        save('station', { call, grid });
        // Drop any ?call= so the saved one is used.
        location.href = location.pathname;
    });
    $('change').addEventListener('click', e => { e.preventDefault(); showSetup(); });

    // The station from the app can turn up later (WSJT-X started after the
    // page) or change (another WSJT-X configuration): follow it.
    if (stationUrl && source !== 'from the address') {
        setInterval(async () => {
            const s = await fetchStation(stationUrl);
            if (!s) return;
            if (!station || s.call !== station.call) { location.reload(); return; }
            if (s.grid && s.grid !== station.grid && gridToLatLon(s.grid)) {
                station.grid = s.grid;
                home = gridToLatLon(s.grid);
                homeMarker?.remove();
                homeMarker = null;
                draw();
            }
        }, STATION_POLL_MS);
    }

    if (!station) {
        $('source').textContent = `No callsign yet: start ${programName}, or type it in.`;
        showSetup();
        return;
    }
    const CALL = station.call;
    // Instant "I heard" from the app's WSJT-X decodes (see pollHeard), only when
    // the callsign came from WSJT-X: then its decodes are this station's.
    const useHeard = !!heardUrl && source === `from ${programName}`;
    // heardRun goes up each time the app restarts: its decode numbers start
    // again from 1, and the store must not take them for ones already seen.
    let heardSeq = 0, heardRun = 0, heardCount = 0, heardUp = false;
    // The Call button: asks WSJT-X to answer a station it decoded.
    const useCall = useHeard && !!callUrl;
    $('states').hidden = !useHeard;
    // All six colours can always be set (Colin, 2026-12-04); the four WSJT-X
    // ones get a note when they can't show yet.
    $('stateColoursNote').hidden = useHeard;
    $('title').textContent = `${CALL} spots`;
    document.title = `${CALL} Spot Map`;
    $('source').textContent = `Callsign ${source}.`;

    // ---- Map ----
    // zoomSnap 0: any zoom, not only whole steps, so one world can fill the window exactly.
    const map = L.map($('map'), { worldCopyJump: true, zoomSnap: 0, zoomDelta: 0.5, wheelPxPerZoomLevel: 120, minZoom: 1 })
        .setView([20, 0], 2);
    // The background map. Esri's maps need no API key.
    let base = baseMap(load('baseMap', DEFAULT_MAP));
    const baseTiles = L.layerGroup().addTo(map);
    const COUNTRY_CREDIT = 'Map: Natural Earth | spots: PSK Reporter';
    // Place names that come as their own layer stay above the night shading.
    map.createPane('smNames').style.zIndex = 360;
    map.getPane('smNames').style.pointerEvents = 'none';
    // The Countries map is drawn here, not loaded as tiles.
    map.createPane('smLand').style.zIndex = 210;
    map.getPane('smLand').style.pointerEvents = 'none';
    const landLayer = L.layerGroup(), countryLabels = L.layerGroup();
    let countries = null, lakes = null, countriesLoading = null;
    // The globe, once it has been asked for, and whether it is showing.
    let drawnScale = 1;
    let globe = null, globeOn = false, globeSpots = [];
    const globeOverlay = () => globe?.setOverlay({
        home, sun: map.hasLayer(night) ? subsolarPoint(Date.now()) : null, grid: gridOn, regions: statesOn ? regions : null,
    });
    // The outlines (about 300 kB) load only when the map is first chosen.
    const loadCountries = () => countriesLoading ??= import('./country-data.js').then(m => {
        const renderer = L.canvas({ pane: 'smLand', padding: 0.5 });
        lakes = decodeLakes(m.LAKES);
        countries = decodeCountries(m.COUNTRIES);
        for (const shift of COPIES) {
            const move = ring => ring.map(([la, lo]) => [la, lo + shift]);
            for (const c of countries) {
                L.polygon(c.rings.map(r => [move(r)]), {
                    renderer, stroke: false, fillOpacity: 1, interactive: false,
                    fillColor: c.cc === 'AQ' ? '#f4f7fa' : COUNTRY_COLOURS[c.colour - 1],
                }).addTo(landLayer);
                L.polyline(c.rings.flatMap(borderLines).map(move), {
                    renderer, color: '#4a4038', weight: 0.8, opacity: 0.75, interactive: false,
                }).addTo(landLayer);
            }
            for (const rings of lakes) {
                L.polygon(rings.map(r => [move(r)]), {
                    renderer, color: '#4a8fbf', weight: 0.6, fillColor: SEA_COLOUR, fillOpacity: 1, interactive: false,
                }).addTo(landLayer);
            }
        }
    }).catch(() => { countriesLoading = null; });
    async function showCountries() {
        if (base.countries) await loadCountries();
        // Asked again: another map may have been chosen while it loaded.
        if (base.countries) { landLayer.addTo(map); countryLabels.addTo(map); } else { landLayer.remove(); countryLabels.remove(); }
    }
    function showBaseMap() {
        $('mapName').textContent = base.name;
        for (const b of $('maps').querySelectorAll('[data-map]')) b.setAttribute('aria-pressed', String(b.dataset.map === base.id));
        $('map').style.background = base.countries ? SEA_COLOUR : '';
        map.attributionControl.removeAttribution(COUNTRY_CREDIT);
        if (base.countries) map.attributionControl.addAttribution(COUNTRY_CREDIT);
        baseTiles.clearLayers();
        base.tiles.forEach(([service, lastZoom], i) => {
            L.tileLayer(tileUrl(service), {
                maxZoom: 16, maxNativeZoom: lastZoom, pane: i > 0 && base.tone !== 'dark' ? 'smNames' : 'tilePane', zIndex: i + 1,
                attribution: i === 0 ? `Tiles &copy; ${esc(base.credit)} | spots: PSK Reporter` : '',
            }).addTo(baseTiles);
        });
        $('map').classList.toggle('sm-onlight', base.tone === 'light');
        $('map').classList.toggle('sm-onphoto', base.tone === 'photo');
    }
    showBaseMap();
    // The grey line goes in its own pane under the spots, so it never covers a marker.
    map.createPane('smNight').style.zIndex = 350;
    const night = L.layerGroup();
    const sunIcon = L.divIcon({ className: 'sm-sun', html: '\u2600', iconSize: [22, 22] });
    function drawGreyLine() {
        night.clearLayers();
        const now = Date.now();
        const poly = nightPolygon(now, 2);
        const line = poly.slice(0, -2);
        const sun = subsolarPoint(now);
        // Three copies side by side, so it is still there after panning past 180 degrees.
        for (const shift of [-360, 0, 360]) {
            const move = pts => pts.map(([la, lo]) => [la, lo + shift]);
            L.polygon(move(poly), { pane: 'smNight', stroke: false, fillColor: base.tone === 'dark' ? '#000' : '#071238', fillOpacity: base.night, interactive: false })
                .addTo(night);
            L.polyline(move(line), { pane: 'smNight', color: '#ffd23d', weight: 1.5, opacity: 0.6, interactive: false })
                .addTo(night);
            L.marker([sun[0], sun[1] + shift], { icon: sunIcon, pane: 'smNight', keyboard: false })
                .bindTooltip(`Sun overhead at ${utcHhmm(now / 1000)} UTC`).addTo(night);
        }
    }
    const showGrey = on => {
        greyBtn.setAttribute('aria-pressed', String(on));
        save('greyShown', on);
        if (on) { drawGreyLine(); night.addTo(map); } else night.remove();
        globeOverlay();
    };
    showGrey(load('greyShown', true) !== false);
    greyBtn.addEventListener('click', () => showGrey(!map.hasLayer(night)));
    setInterval(() => { if (map.hasLayer(night)) { drawGreyLine(); globeOverlay(); } }, GREY_LINE_MS);

    // ---- States and provinces, and grid squares ----
    // Under the grey line and the spots, and never in the way of the mouse.
    // Both show more as you zoom in: state abbreviations, then full names;
    // grid fields, then squares, then subsquares.
    for (const [pane, z] of [['smRegions', 320], ['smGrid', 330], ['smMapLabels', 340]]) {
        map.createPane(pane).style.zIndex = z;
        map.getPane(pane).style.pointerEvents = 'none';
    }
    const statesBtn = $('statesBtn'), gridBtn = $('gridBtn');
    const regionLines = L.layerGroup(), regionLabels = L.layerGroup(), gridLayer = L.layerGroup();
    const regionRenderer = L.canvas({ pane: 'smRegions', padding: 0.5 });
    const gridRenderer = L.canvas({ pane: 'smGrid', padding: 0.5 });
    const REGION_ZOOM = 3, REGION_ABBR_ZOOM = 3.5, REGION_NAME_ZOOM = 5, GRID_COLOUR = '#9d8cff';
    const regionStyle = () => base.tone === 'light'
        ? { color: '#3a4250', opacity: 0.6 } : { color: base.tone === 'photo' ? '#e6ebf2' : '#aab4c4', opacity: 0.55 };
    const gridStyle = () => base.tone === 'light'
        ? { color: '#4326b8', opacity: 0.5 } : { color: GRID_COLOUR, opacity: base.tone === 'photo' ? 0.7 : 0.45 };
    let regions = null, regionsLoading = null, statesOn = false, gridOn = false;
    // The outlines (about 80 kB) load only when States is first switched on.
    const loadRegions = () => regionsLoading ??= import('./region-data.js').then(m => {
        regions = decodeRegions(m.REGIONS);
        for (const shift of COPIES) {
            for (const r of regions) {
                L.polygon(r.rings.map(ring => ring.map(([la, lo]) => [la, lo + shift])), {
                    renderer: regionRenderer, ...regionStyle(), weight: 1, fill: false, interactive: false,
                }).addTo(regionLines);
            }
        }
    }).catch(() => { regionsLoading = null; });
    const mapLabel = (lat, lon, text, cls, pane = 'smMapLabels') => L.marker([lat, lon], {
        icon: L.divIcon({ className: 'sm-maplabel ' + cls, html: `<span>${esc(text)}</span>`, iconSize: null }),
        pane, interactive: false, keyboard: false,
    });
    function drawOverlays() {
        const z = map.getZoom(), b = map.getBounds().pad(0.1);
        const view = { south: b.getSouth(), west: b.getWest(), north: b.getNorth(), east: b.getEast() };
        const inView = (lat, lon) => lat >= view.south && lat <= view.north && lon >= view.west && lon <= view.east;
        countryLabels.clearLayers();
        if (base.countries && countries) {
            // A little later than Natural Earth suggests, or Europe's names run together.
            const COUNTRY_NAME_LATER = 0.6;
            // Not for a country whose states are named instead.
            const named = statesOn && regions && z >= REGION_ABBR_ZOOM ? new Set(regions.map(r => r.cc)) : new Set();
            for (const shift of COPIES) {
                for (const c of countries) {
                    if (z < c.labelZoom + COUNTRY_NAME_LATER || named.has(c.cc) || !inView(c.lat, c.lon + shift)) continue;
                    mapLabel(c.lat, c.lon + shift, c.name, 'sm-country', 'smNames').addTo(countryLabels);
                }
            }
        }
        regionLabels.clearLayers();
        if (statesOn && regions && z >= REGION_ZOOM) {
            regionLines.addTo(map);
            regionLabels.addTo(map);
            if (z >= REGION_ABBR_ZOOM && !base.stateNames) {   // not twice
                for (const shift of COPIES) {
                    for (const r of regions) {
                        if (!inView(r.lat, r.lon + shift)) continue;
                        const text = z >= REGION_NAME_ZOOM || !r.abbr ? r.name : r.abbr;
                        mapLabel(r.lat, r.lon + shift, text, 'sm-region').addTo(regionLabels);
                    }
                }
            }
        } else {
            regionLines.remove();
            regionLabels.remove();
        }
        gridLayer.clearLayers();
        if (gridOn) {
            const g = gridFor(view, z);
            for (const line of g.lines) {
                L.polyline(line, { renderer: gridRenderer, ...gridStyle(), weight: 1, interactive: false }).addTo(gridLayer);
            }
            for (const l of g.labels) mapLabel(l.lat, l.lon, l.text, 'sm-grid sm-grid' + g.level.chars).addTo(gridLayer);
            gridLayer.addTo(map);
        } else {
            gridLayer.remove();
        }
        globeOverlay();
    }
    const showStates = async on => {
        statesOn = on;
        statesBtn.setAttribute('aria-pressed', String(on));
        save('statesShown', on);
        if (on) await loadRegions();
        drawOverlays();
    };
    const showGrid = on => {
        gridOn = on;
        gridBtn.setAttribute('aria-pressed', String(on));
        save('gridShown', on);
        drawOverlays();
    };
    statesBtn.addEventListener('click', () => showStates(!statesOn));
    gridBtn.addEventListener('click', () => showGrid(!gridOn));
    map.on('moveend', drawOverlays);
    const chooseMap = id => {
        if (id === base.id) return;
        base = baseMap(id);
        save('baseMap', base.id);
        showBaseMap();
        regionLines.eachLayer(l => l.setStyle(regionStyle()));
        if (map.hasLayer(night)) drawGreyLine();
        drawOverlays();
        redraw();
        showCountries().then(drawOverlays);
        if (globeOn) globe?.setMap(base, countries && { countries, lakes });
    };
    // ---- Maps box: a small picture of each map. It stays open, so you can try one after another. ----
    let thumbsDrawn = false;
    async function drawThumbs() {
        if (thumbsDrawn) return;
        thumbsDrawn = true;
        for (const img of $('maps').querySelectorAll('img[data-src]')) img.src = img.dataset.src;
        await loadCountries();
        const g = $('maps').querySelector('canvas')?.getContext('2d');
        if (!g) return;
        if (!countries) { thumbsDrawn = false; return; }
        const n = g.canvas.width;
        const y = la => n / 2 - n / (2 * Math.PI) * Math.log(Math.tan(Math.PI / 4 + Math.max(-85, Math.min(85, la)) * Math.PI / 360));
        g.fillStyle = SEA_COLOUR;
        g.fillRect(0, 0, n, n);
        for (const c of countries) {
            g.fillStyle = c.cc === 'AQ' ? '#f4f7fa' : COUNTRY_COLOURS[c.colour - 1];
            g.beginPath();
            for (const r of c.rings) {
                r.forEach(([la, lo], i) => g[i ? 'lineTo' : 'moveTo']((lo + 180) / 360 * n, y(la)));
                g.closePath();
            }
            g.fill();
        }
    }
    showMaps = on => {
        if (on) { showColours(false); drawThumbs(); }
        $('maps').hidden = !on;
        $('mapsBtn').setAttribute('aria-expanded', String(on));
    };
    $('mapsBtn').addEventListener('click', () => showMaps($('maps').hidden));
    $('mapsClose').addEventListener('click', () => { showMaps(false); $('mapsBtn').focus(); });
    $('maps').addEventListener('click', ev => {
        const b = ev.target.closest('[data-map]');
        if (b) chooseMap(b.dataset.map);
    });
    const mapsEsc = ev => { if (ev.key === 'Escape' && !$('maps').hidden) { showMaps(false); $('mapsBtn').focus(); } };
    $('maps').addEventListener('keydown', mapsEsc);
    $('mapsBtn').addEventListener('keydown', mapsEsc);   // focus is still here when the box has just opened
    // The high SWR / ALC warning (txalert/tx-alert.js) goes at the foot of the
    // map here: at the top of the page it covered the buttons (Colin, 2026-12-16).
    const placeAlert = () => {
        const r = $('map').getBoundingClientRect(), st = document.documentElement.style;
        st.setProperty('--tx-alert-top', 'auto');
        st.setProperty('--tx-alert-bottom', `${Math.round(innerHeight - r.bottom + 44)}px`);
        st.setProperty('--tx-alert-left', `${Math.round(r.left + r.width / 2)}px`);
        st.setProperty('--tx-alert-room', `${Math.round(r.width)}px`);
    };
    new ResizeObserver(placeAlert).observe($('map'));
    window.addEventListener('resize', placeAlert);
    showCountries().then(drawOverlays);
    showGrid(load('gridShown', false) === true);
    showStates(load('statesShown', true) !== false);
    const layers = { rbn: L.layerGroup().addTo(map), heardMe: L.layerGroup().addTo(map), iHeard: L.layerGroup().addTo(map) };
    const markers = new Map();   // kind:call -> marker, for a click in the list
    const store = new SpotStore();
    let home = gridToLatLon(station.grid);
    let homeMarker = null;

    // ---- The view: the whole world, or where you left it ----
    let worldMode = false, worldLon = null, settingView = false;
    // World lights up while the whole world is showing, like the other buttons.
    const setWorldMode = on => { worldMode = on; $('worldBtn').setAttribute('aria-pressed', String(on)); };
    const setViewQuietly = (centre, zoom) => {
        settingView = true;
        try { map.setView(centre, zoom, { animate: false }); } finally { settingView = false; }
    };
    function fitWorld() {
        setWorldMode(true);
        save('view', { world: true });
        const size = map.getSize();
        if (!size.x || !size.y) return;          // not laid out yet: the resize watcher calls again
        // One world across the window, unless that is taller than the window and would
        // cut off land between WORLD_NORTH and WORLD_SOUTH (Svalbard to Cape Horn). Then
        // zoom out until that fits; the map repeats at the sides, spots and all.
        const band = lat => map.project([lat, 0], 0).y;
        const bandPx = band(WORLD_SOUTH) - band(WORLD_NORTH);   // at zoom 0
        const zoom = Math.min(Math.log2(size.x / 256), Math.log2(size.y / bandPx));
        worldLon = home ? home[1] : 0;
        const x = map.project([0, worldLon], zoom).x;
        const mid = (map.project([WORLD_NORTH, 0], zoom).y + map.project([WORLD_SOUTH, 0], zoom).y) / 2;
        const worldPx = 256 * Math.pow(2, zoom);
        const y = Math.min(Math.max(mid, size.y / 2), worldPx - size.y / 2);
        setViewQuietly(map.unproject([x, y], zoom), zoom);
    }
    const view = load('view', null);
    if (view && !view.world && Number.isFinite(view.zoom) && Number.isFinite(view.lat) && Number.isFinite(view.lng)) {
        setViewQuietly([view.lat, view.lng], view.zoom);
    } else {
        fitWorld();
    }
    // Pan or zoom by hand and the page remembers that view instead.
    map.on('dragstart zoomstart', () => { if (!settingView) setWorldMode(false); });
    map.on('moveend', () => {
        if (settingView || worldMode) return;
        const c = map.getCenter();
        save('view', { lat: c.lat, lng: c.lng, zoom: map.getZoom() });
    });
    $('worldBtn').addEventListener('click', () => {
        if (globeOn && globe) globe.flyTo(...globeHome(), 1); else fitWorld();
    });

    // ---- The globe ----
    const globeBtn = $('globeBtn'), globeBox = $('globe');
    // You in the middle, but not so far north or south that the other half is lost.
    const globeHome = () => home ? [Math.max(-35, Math.min(35, home[0])), home[1]] : [20, 0];
    async function showGlobe(on) {
        globeOn = on;
        globeBtn.setAttribute('aria-pressed', String(on));
        save('globeShown', on);
        // The Countries map's outlines give every globe its borders and names.
        if (on) await loadCountries();
        if (globeOn !== on) return;          // clicked again while they loaded
        $('map').classList.toggle('sm-globeon', on);
        globeBox.hidden = !on;
        if (!on) return;
        if (!globe) {
            const [lat, lon] = globeHome();
            globe = createGlobe(globeBox, {
                view: { lat, lon, zoom: 1, ...load('globeView', null) },
                onView: v => save('globeView', v),
                onEmptyClick: ll => pointPopup(ll),
            });
            // So a drag or a click on the globe doesn't move the flat map under it.
            L.DomEvent.disableClickPropagation(globeBox);
            L.DomEvent.disableScrollPropagation(globeBox);
        }
        globe.resize();
        globeOverlay();
        globe.setSpots(globeSpots);
        globe.setMap(base, countries && { countries, lakes });
    }
    if (globeSupported()) {
        globeBtn.addEventListener('click', () => showGlobe(!globeOn));
        if (load('globeShown', false) === true) showGlobe(true);
    } else {
        globeBtn.disabled = true;
        globeBtn.title = 'This browser can\'t draw the globe: it needs WebGL 2.';
    }

    showList(load('listShown', true) !== false);
    showBands(load('bandsShown', true) !== false);
    showBest(load('bestShown', true) !== false);
    listBtn.addEventListener('click', () => showList(list.hidden));
    bandsBtn.addEventListener('click', () => showBands(bands.hidden));
    bestBtn.addEventListener('click', () => showBest(best.hidden));

    // ---- Grip between map and list ----
    grip.addEventListener('pointerdown', e => {
        e.preventDefault();
        grip.setPointerCapture(e.pointerId);
        grip.classList.add('sm-dragging');
        const body = root.querySelector('.sm-body');
        const move = ev => {
            const right = body.getBoundingClientRect().right;
            const w = Math.min(Math.max(200, right - ev.clientX), body.clientWidth * 0.8);
            side.style.width = Math.round(w) + 'px';
            map.invalidateSize();
        };
        const up = () => {
            grip.classList.remove('sm-dragging');
            grip.removeEventListener('pointermove', move);
            grip.removeEventListener('pointerup', up);
            grip.removeEventListener('pointercancel', up);
            save('listWidth', parseInt(side.style.width, 10));
        };
        grip.addEventListener('pointermove', move);
        grip.addEventListener('pointerup', up);
        grip.addEventListener('pointercancel', up);
    });
    grip.addEventListener('keydown', e => {
        if (e.key !== 'ArrowLeft' && e.key !== 'ArrowRight') return;
        e.preventDefault();
        const w = parseInt(side.style.width, 10) + (e.key === 'ArrowLeft' ? 30 : -30);
        side.style.width = Math.max(200, w) + 'px';
        save('listWidth', parseInt(side.style.width, 10));
        map.invalidateSize();
    });
    new ResizeObserver(() => { map.invalidateSize(); if (worldMode) fitWorld(); }).observe($('map'));

    // ---- Drawing ----
    const kindsShown = () => kindsSel.value === 'both' ? KINDS : [kindsSel.value];
    let drawPending = false;
    const scheduleDraw = () => {
        if (drawPending) return;
        drawPending = true;
        setTimeout(() => { drawPending = false; draw(); }, 300);
    };
    redraw = scheduleDraw;
    // The station whose Call popup is open. A redraw rebuilds every marker,
    // which closes it, so draw() opens it again on the new marker.
    let openCall = '', redrawing = false;
    let rotatorOn = false;   // a rotator port is set up: Turn buttons in the popups
    // Settings, Rotator tab: "Turn the beam when I call a station" (off by
    // default). Calling a station (double-click, or its Call button) then
    // turns the rotator to the short-path heading too. A single click never does.
    let turnOnCall = false;
    const callBeams = new Map();   // call -> short-path heading, for stations that can be called
    const RBN_HIT_RADIUS = 9;
    const HIT_RADIUS = 16;   // pixels round a dot that hover and click it
    map.on('popupopen', e => { openCall = e.popup.getElement()?.querySelector('.sm-pop')?.dataset.key ?? ''; });
    let lastPopupClose = 0;
    map.on('popupclose', () => { lastPopupClose = performance.now(); if (!redrawing) openCall = ''; });

    // ---- "No spots yet" notice ----
    // Shown once the history has been asked for and nothing at all is on the
    // map, so an empty map is explained instead of looking broken. PSK Reporter
    // can know a callsign was heard (its search answer) yet send no reports.
    const empty = { asked: 0, heardAt: {} };
    let rbnOn = false;
    let rbnItems = [];       // the RBN stations as the app last gave them, empty when switched off
    let rbnShown = null;     // says how many are on the map
    // The notice's X closes it until the page is opened again (Colin, 2026-12-18).
    let emptyClosed = false;
    const closeX = '<button type="button" class="sm-nospots-x" data-sm-close title="Close" aria-label="Close this notice">&times;</button>';
    $('nospots').addEventListener('click', e => {
        if (!e.target.closest('[data-sm-close]')) return;
        e.stopPropagation();
        emptyClosed = true;
        $('nospots').hidden = true;
    });
    function showEmpty(now) {
        const el = $('nospots');
        if (emptyClosed || store.within(now, 86400, KINDS).length) { el.hidden = true; return; }
        // Why an empty map can stay empty for a few minutes (Colin, 2026-12-04).
        const why = 'Spots can take several minutes to show. Programs such as WSJT-X send their reports to PSK Reporter '
            + 'in batches, about every 5 minutes, so a new spot can be that late. And PSK Reporter lets this page ask '
            + 'for the last 24 hours only about once every 5 minutes, so the <b>Heard me</b> history loads first '
            + 'and <b>I heard</b> about 5 minutes later.';
        if (!empty.asked) {
            el.innerHTML = `${closeX}<b>Waiting for spots for ${esc(CALL)}.</b> ${why}`;
            el.hidden = false;
            return;
        }
        const hhmm = s => new Date(s * 1000).toISOString().slice(11, 16);
        const known = KINDS.map(k => empty.heardAt[k]).filter(t => t && now - t < 86400);
        let html = `${closeX}<b>No spots yet for ${esc(CALL)}.</b> `;
        html += known.length
            ? `PSK Reporter says ${esc(CALL)} was last spotted at ${hhmm(Math.max(...known))} UTC, but it sent no reports for the last 24 hours. Its history service is probably running behind. `
            : 'PSK Reporter has nothing for the last 24 hours. ';
        html += `New spots appear here as soon as they arrive: <b>Heard me</b> when someone hears you transmit, `
            + (useHeard
                ? `and <b>I heard</b> as soon as ${esc(programName)} decodes a station whose grid is known.`
                : `and <b>I heard</b> when ${esc(programName)} reports what you decode to PSK Reporter `
                  + `(${esc(programName)} Settings, Reporting tab: tick Enable PSK Reporter Spotting).`);
        if (rbnOn) html += '<br>RBN is on: a receiver that hears you calling CQ on CW or RTTY shows here without that wait.';
        html += `<br>${why}`;
        el.innerHTML = html;
        el.hidden = false;
    }

    function draw() {
        const now = Date.now() / 1000;
        const windowSecs = Number(windowSel.value);
        if (!home && store.gridFromSpots) home = gridToLatLon(store.gridFromSpots);
        if (home && !homeMarker) {
            homeMarker = L.layerGroup(COPIES.map(shift =>
                L.circleMarker([home[0], home[1] + shift], { radius: 9, color: '#fff', weight: 2, fillColor: '#ffd23d', fillOpacity: 1 })
                    .bindTooltip(esc(CALL)))).addTo(map);
        }
        // Home found after the start: centre the whole-world view on it.
        if (worldMode && home && worldLon !== home[1]) fitWorld();
        showEmpty(now);
        const shown = kindsShown();
        const longPath = pathSel.value === 'long';
        const newestLines = linesSel.value === 'new';
        const oldDot = newestLines ? 5 : 7;
        const scale = newestLines ? dotScale(map.getZoom()) : 1;
        drawnScale = scale;
        const ring = fresh => (fresh ? 11 : oldDot) * scale + (fresh ? 1.5 : 1);
        const reopen = openCall;
        redrawing = true;
        markers.clear();
        callBeams.clear();
        globeSpots = [];
        const rbnGlobe = drawRbnStations(now, windowSecs, scale);
        for (const kind of KINDS) {
            layers[kind].clearLayers();
            const spots = store.within(now, windowSecs, [kind], bandFilter);
            $('n' + kind).textContent = spots.length;
            if (!shown.includes(kind)) continue;
            for (const s of [...spots].sort((a, b) => a.t - b.t)) {   // the newest on top
                const ll = spotLatLon(s);
                const fresh = now - s.t < (newestLines ? newestSecs(kind, heardUp) : FRESH_SECS);
                const approx = s.approx !== undefined;
                const st = spotState(s, now);
                const col = COLOURS[st || kind];
                const line = kind === 'heardMe' ? `${s.call} heard ${CALL}` : `${CALL} heard ${s.call}`;
                const snr = s.snr !== null ? ` · ${s.snr} dB` : '';
                const where = approx ? `${esc(s.approx)}, approximate position (from the callsign)` : esc(s.grid);
                const doing = st ? `<br>${esc(stateText(s, st))}` : '';
                // Long path: its distance in the tooltip. The list and Best DX stay short path.
                const lpKm = longPath && home && !approx ? longPathKm(home, ll) : null;
                const lp = lpKm !== null ? `<br>Long path ${formatDistance(lpKm, unitsSel.value === 'mi')}` : '';
                // The beam heading from home, short and long path.
                const beam = home ? bearingDeg(home, ll) : null;
                const beamLine = beam !== null ? `<br>Beam ${beam}° ${compassPoint(beam)} · long path ${(beam + 180) % 360}°` : '';
                const key = kind + ':' + s.call;
                const tip = `<b>${esc(line)}</b><br>${esc(s.band)} ${esc(s.mode)}${snr}${s.speed ? ` · ${esc(s.speed)}` : ''}${s.rbn ? '<br>Reverse Beacon Network' : ''}<br>${where} · ${ago(s.t)}${lp}${beamLine}${doing}`
                    + (useCall && s.ws ? '<br><i>Double-click to call</i>' : '')
                    + (rotatorOn && beam !== null && !(useCall && s.ws) ? '<br><i>Click to turn the rotator</i>' : '')
                    + (panels.has('lookup') ? '<br><i>Right-click for station details</i>' : '');
                // A great circle from home, the short or the long way, one copy per world.
                const path = home && (fresh || !newestLines) ? greatCirclePath(home, ll, longPath) : null;
                const popup = useCall && s.ws ? () => callPopup(s, key, beam)
                    : rotatorOn && beam !== null ? () => turnPopup(s, key, beam, approx) : null;
                globeSpots.push({
                    key, ll, path, col, fresh, approx, tip, popup, size: fresh ? 11 : oldDot, scale: newestLines ? dotScale : null, t: s.t,
                    onDouble: useCall && s.ws ? () => sendCall(s.call) : null,
                    onContext: () => lookupCall(s.call),
                });
                // On a coloured map, lines and dots get a dark edge, or yellow
                // and white ones are lost against the land.
                const edge = base.tone !== 'dark';
                for (const shift of COPIES) {
                    const at = [ll[0], ll[1] + shift];
                    if (path) {
                        const pts = path.map(([la, lo]) => [la, lo + shift]);
                        if (edge) {
                            L.polyline(pts, {
                                color: '#000', weight: fresh ? 4.5 : 3, opacity: fresh ? 0.55 : 0.25, interactive: false,
                            }).addTo(layers[kind]);
                        }
                        L.polyline(pts, {
                            color: col, weight: fresh ? 2 : (edge ? 1.6 : 1),
                            opacity: edge ? (fresh ? 1 : 0.9) : (fresh ? 0.8 : 0.3),
                            dashArray: approx ? '4 6' : null,
                            interactive: false,   // a click near a dot reaches the dot, not its line
                        }).addTo(layers[kind]);
                    }
                    if (edge) {
                        L.circleMarker(at, {
                            radius: ring(fresh), color: '#000', weight: approx ? 4 : 2, opacity: approx ? 0.45 : 0.8,
                            fill: false, interactive: false,
                        }).addTo(layers[kind]);
                    }
                    // An approximate position (country centre) is a hollow, dashed ring.
                    L.circleMarker(at, approx ? {
                        radius: (fresh ? 11 : oldDot) * scale, color: col, weight: 2, dashArray: '3 3',
                        fillColor: col, fillOpacity: 0.12, interactive: false,
                    } : {
                        radius: (fresh ? 11 : oldDot) * scale, color: fresh ? '#fff' : '#111', weight: fresh ? 2 : 1,
                        fillColor: col, fillOpacity: 0.9, interactive: false,
                    }).addTo(layers[kind]);
                    // The mouse works on an invisible ring round the dot, so it
                    // needn't be exactly on a small dot to hover or click it.
                    const m = L.circleMarker(at, {
                        radius: HIT_RADIUS, stroke: false, fill: true, fillColor: '#000', fillOpacity: 0,
                        bubblingMouseEvents: false,   // a click on a station isn't also a click on the map
                    }).bindTooltip(tip).addTo(layers[kind]);
                    if (useCall && s.ws) {
                        if (beam !== null) callBeams.set(s.call, beam);
                        m.bindPopup(popup, { maxWidth: 280 });
                        // Double-click calls straight away, without zooming the map.
                        m.on('dblclick', e => { L.DomEvent.stop(e); m.openPopup(); sendCall(s.call); });
                    } else if (popup) {
                        m.bindPopup(popup, { maxWidth: 280 });
                    }
                    // Right-click: the station's details in the Lookup panel.
                    m.on('contextmenu', e => { L.DomEvent.stop(e); lookupCall(s.call); });
                    if (shift === 0) markers.set(kind + ':' + s.call, m);
                }
            }
        }
        globeSpots.sort((a, b) => a.t - b.t);
        globeSpots.unshift(...rbnGlobe);   // under the others there too
        if (globeOn && globe) { globeOverlay(); globe.setSpots(globeSpots); }
        redrawing = false;
        const again = reopen ? markers.get(reopen) : null;
        if (again?.getPopup()) {
            const p = again.getPopup();
            p.options.autoPan = false;   // don't move the map under the mouse
            again.openPopup();
            p.options.autoPan = true;
        } else {
            openCall = '';
        }
        drawList(now, windowSecs, shown);
        drawBands(now, windowSecs, shown);
        drawBest(now, windowSecs, shown);
    }

    // Stations calling CQ that the Reverse Beacon Network heard: small dots with
    // no line, under the others, since the operator may hear none of them.
    // Returns them for the globe.
    function drawRbnStations(now, windowSecs, scale) {
        layers.rbn.clearLayers();
        const list = rbnStations(rbnItems, { nowSecs: now, windowSecs, band: bandFilter, own: CALL });
        rbnShown?.(list.length);
        return list.map(s => {
            const key = 'rbn:' + s.call;
            const beam = home ? bearingDeg(home, s.ll) : null;
            const tip = `<b>${esc(s.call)}</b> calling CQ<br>${rbnFacts(s)}<br>Heard by ${esc(s.by)} (Reverse Beacon Network) · ${ago(s.t)}`
                + `<br>${esc(s.approx)}, approximate position (from the callsign)`
                + (tune ? '<br><i>Click to tune to it</i>' : '')
                + (panels.has('lookup') ? '<br><i>Right-click for station details</i>' : '');
            const popup = () => rbnPopup(s, key, beam);
            for (const shift of COPIES) {
                const at = [s.ll[0], s.ll[1] + shift];
                L.circleMarker(at, {
                    radius: 5 * scale, color: base.tone === 'dark' ? '#111' : '#000', weight: 1, opacity: 0.9,
                    fillColor: COLOURS.rbn, fillOpacity: 0.95, interactive: false,
                }).addTo(layers.rbn);
                // A smaller ring for the mouse than the others': they are often close together.
                const m = L.circleMarker(at, {
                    radius: RBN_HIT_RADIUS, stroke: false, fill: true, fillColor: '#000', fillOpacity: 0, bubblingMouseEvents: false,
                }).bindTooltip(tip).bindPopup(popup, { maxWidth: 280 }).addTo(layers.rbn);
                m.on('contextmenu', e => { L.DomEvent.stop(e); lookupCall(s.call); });
                if (shift === 0) markers.set(key, m);
            }
            return {
                key, ll: s.ll, path: null, col: COLOURS.rbn, fresh: false, approx: false, tip, popup, size: 5,
                scale: linesSel.value === 'new' ? dotScale : null, t: s.t, onDouble: null, onContext: () => lookupCall(s.call),
            };
        });
    }
    const rbnFacts = s => [`${(s.hz / 1000).toFixed(1)} kHz`, s.mode, s.speed, s.snr !== null ? `${s.snr} dB` : ''].filter(Boolean).map(esc).join(' · ');
    const tuneMsgs = new Map();   // call -> the last result of its Tune button, kept through redraws
    function rbnPopup(s, key, beam) {
        const last = tuneMsgs.get(s.call);
        return `<div class="sm-pop" data-key="${esc(key)}"><p><b>${esc(s.call)}</b> · ${rbnFacts(s)}</p>`
            + `<p class="sm-popnote">Calling CQ. Heard by ${esc(s.by)}, ${ago(s.t)}. You may not hear it yourself.</p>`
            + (tune ? `<button type="button" data-tune="${s.hz}" data-tunemode="${esc(s.mode)}" data-tunecall="${esc(s.call)}">Tune VFO A to ${(s.hz / 1000).toFixed(1)} kHz</button>`
                + `<p class="sm-popnote" data-tunemsg role="status">${last && Date.now() - last.t < 60000 ? esc(last.text) : ''}</p>` : '')
            + (rotatorOn && beam !== null ? `<p class="sm-popnote">Approximate heading: ${esc(s.approx)} (from the callsign).</p>${turnButtons(beam)}` : '') + '</div>';
    }
    async function tuneTo(btn) {
        const { tunecall: call, tunemode: mode } = btn.dataset, hz = Number(btn.dataset.tune);
        btn.disabled = true;
        const ok = await tune(hz, mode).catch(() => false);
        btn.disabled = false;
        const text = ok ? `VFO A is on ${(hz / 1000).toFixed(1)} kHz.` : 'The radio could not be tuned.';
        tuneMsgs.set(call, { text, t: Date.now() });
        // A redraw may have put a new popup in this one's place.
        for (const b of root.querySelectorAll('button[data-tunecall]')) {
            if (b.dataset.tunecall === call) b.closest('.sm-pop').querySelector('[data-tunemsg]').textContent = text;
        }
    }

    function drawBest(now, windowSecs, shown) {
        const top = bestDx(store.within(now, windowSecs, KINDS, bandFilter), home);
        const miles = unitsSel.value === 'mi';
        const windowText = WINDOWS.find(([v]) => v === windowSecs)?.[1] ?? '';
        $('bestNote').textContent = (bandFilter ? `on ${bandFilter}, ` : '') + `last ${windowText}`;
        $('bestRows').innerHTML = KINDS.map(kind => {
            const s = top[kind];
            const dot = `<span><span class="sm-dot" style="background:${COLOURS[kind]}"></span>${KIND_LABEL[kind]}</span>`;
            const dim = shown.includes(kind) ? '' : ' sm-dim';
            if (!s) {
                const why = home ? 'none yet' : 'needs your grid square';
                return `<button type="button" class="sm-bestrow${dim}" disabled>${dot}<span class="sm-muted">${why}</span></button>`;
            }
            const what = kind === 'heardMe' ? `${s.call} heard ${CALL}` : `${CALL} heard ${s.call}`;
            const snr = s.snr !== null ? `, ${s.snr} dB` : '';
            return `<button type="button" class="sm-bestrow${dim}" data-key="${esc(kind + ':' + s.call)}"`
                + ` title="${esc(`${what} on ${s.band} ${s.mode}${snr}, ${s.grid}, ${ago(s.t)}. Click to find it on the map`)}">`
                + `${dot}<span class="sm-bcall">${esc(s.call)}</span>`
                + `<span class="sm-muted">${esc(s.band)} ${utcHhmm(s.t)}</span>`
                + `<span class="sm-bkm">${formatDistance(s.km, miles)}</span></button>`;
        }).join('');
    }

    function drawBands(now, windowSecs, shown) {
        const rows = store.bandCounts(now, windowSecs);
        // A picked band with nothing left in the window keeps its row, so it can be seen and cleared.
        if (bandFilter && !rows.some(r => r.band === bandFilter)) rows.push({ band: bandFilter, heardMe: 0, iHeard: 0 });
        const max = Math.max(1, ...rows.map(r => Math.max(r.heardMe, r.iHeard)));
        const windowText = WINDOWS.find(([v]) => v === windowSecs)?.[1] ?? '';
        const cell = (r, kind) => {
            const n = r[kind];
            const what = kind === 'heardMe' ? `${n} station${n === 1 ? '' : 's'} heard ${CALL} on ${r.band}`
                                            : `${CALL} heard ${n} station${n === 1 ? '' : 's'} on ${r.band}`;
            const fill = n ? `<span class="sm-bfill" style="width:${(100 * n / max).toFixed(1)}%;background:${COLOURS[kind]}"></span>` : '';
            return `<td class="${shown.includes(kind) ? '' : 'sm-dim'}" title="${esc(what + ', last ' + windowText)}">`
                + `<div class="sm-bcell"><span class="sm-track">${fill}</span><span class="sm-count">${n}</span></div></td>`;
        };
        $('bandRows').innerHTML = rows.map(r => {
            const on = r.band === bandFilter;
            return `<tr role="button" tabindex="0" aria-pressed="${on}" data-band="${esc(r.band)}"`
                + ` aria-label="${esc(r.band)}: heard me ${r.heardMe}, I heard ${r.iHeard}. ${on ? 'Click to show all bands' : 'Click to show only this band'}">`
                + `<td>${esc(r.band)}</td>${cell(r, 'heardMe')}${cell(r, 'iHeard')}</tr>`;
        }).join('');
        $('bandsEmpty').hidden = rows.length > 0;
        $('bandsNote').textContent = bandFilter ? `showing ${bandFilter} only` : `stations, last ${windowText}`;
        $('allBands').hidden = !bandFilter;
        $('title').textContent = `${CALL} spots` + (bandFilter ? ` on ${bandFilter}` : '');
    }

    function drawList(now, windowSecs, shown) {
        const rows = listRows(store.within(now, windowSecs, shown, bandFilter), home, sort.key, sort.desc);
        const miles = unitsSel.value === 'mi';
        $('rows').innerHTML = rows.map(r => {
            const age = now - r.t;
            const cls = age < FRESH_SECS ? 'sm-fresh' : age > 3600 ? 'sm-old' : '';
            const approx = r.approx !== undefined;
            const where = approx ? `${r.approx}, approximate position from the callsign` : r.grid;
            const st = spotState(r, now);
            const col = COLOURS[st || r.kind];
            const tip = `${KIND_LABEL[r.kind]}${r.rbn ? ' (Reverse Beacon Network)' : ''} · ${r.mode} · ${where} · ${ago(r.t)}${st ? ' · ' + stateText(r, st) : ''}`;
            const dot = approx
                ? `<span class="sm-dot sm-approx" style="color:${col}" aria-label="${KIND_LABEL[r.kind]}, approximate position"></span>`
                : `<span class="sm-dot" style="background:${col}" aria-label="${KIND_LABEL[r.kind]}"></span>`;
            const tag = st ? `<span class="sm-state" title="${esc(STATE_LABEL[st])}">${STATE_SHORT[st]}</span>` : '';
            const km = formatDistance(r.km, miles);
            return `<tr class="${cls}" data-key="${esc(r.kind + ':' + r.call)}" title="${esc(tip)}">`
                + `<td>${dot}${esc(r.call)}${tag}</td>`
                + `<td>${esc(r.band)}</td>`
                + `<td class="sm-num">${r.snr === null ? '' : esc(r.snr)}</td>`
                + `<td class="sm-num">${approx && km ? '~' + km : km}</td>`
                + `<td class="sm-num">${utcHhmm(r.t)}</td></tr>`;
        }).join('');
        $('empty').hidden = rows.length > 0;
        for (const th of root.querySelectorAll('.sm-list th')) {
            th.setAttribute('aria-sort', th.dataset.sort === sort.key ? (sort.desc ? 'descending' : 'ascending') : 'none');
        }
    }

    root.querySelector('.sm-list thead').addEventListener('click', e => {
        const key = e.target.closest('th')?.dataset.sort;
        if (!key) return;
        // A new column starts the useful way round: newest, strongest, furthest first; calls and bands A-Z.
        sort = key === sort.key ? { key, desc: !sort.desc } : { key, desc: !(key === 'call' || key === 'band') };
        save('sort', sort);
        draw();
    });
    const findOnMap = key => {
        const m = markers.get(key);
        if (!m) return;
        if (globeOn && globe) { globe.show(key); return; }
        map.setView(m.getLatLng(), Math.max(map.getZoom(), 4));
        if (m.getPopup()) m.openPopup(); else m.openTooltip();
    };
    $('rows').addEventListener('click', e => findOnMap(e.target.closest('tr')?.dataset.key));
    $('rows').addEventListener('dblclick', e => {
        const key = e.target.closest('tr')?.dataset.key ?? '';
        if (!useCall || !markers.get(key)?.getPopup()) return;
        window.getSelection?.()?.removeAllRanges();
        findOnMap(key);
        sendCall(key.slice(key.indexOf(':') + 1));
    });
    $('bestRows').addEventListener('click', e => findOnMap(e.target.closest('button')?.dataset.key));
    // Right-click on a spot in the list or the best DX: the station's details
    // in the Lookup panel (Colin, 2026-12-04).
    const lookupCall = call => { if (call && panels.has('lookup')) panels.lookup(call); };
    for (const [box, sel] of [[$('rows'), 'tr'], [$('bestRows'), 'button']]) {
        box.addEventListener('contextmenu', e => {
            const key = e.target.closest(sel)?.dataset.key;
            if (!key || !panels.has('lookup')) return;
            e.preventDefault();
            lookupCall(key.slice(key.indexOf(':') + 1));
        });
    }
    const pickBand = band => { bandFilter = band === bandFilter ? '' : band; draw(); };
    $('bandRows').addEventListener('click', e => {
        const tr = e.target.closest('tr');
        if (tr) pickBand(tr.dataset.band);
    });
    $('bandRows').addEventListener('keydown', e => {
        if (e.key !== 'Enter' && e.key !== ' ') return;
        const tr = e.target.closest('tr');
        if (!tr) return;
        e.preventDefault();
        const band = tr.dataset.band;
        pickBand(band);
        // The rows are redrawn: keep the keyboard on the same band.
        [...$('bandRows').rows].find(r => r.dataset.band === band)?.focus();
    });
    $('allBands').addEventListener('click', () => { bandFilter = ''; draw(); });
    windowSel.addEventListener('change', () => { save('window', Number(windowSel.value)); draw(); });
    kindsSel.addEventListener('change', () => { save('kinds', kindsSel.value); draw(); });
    unitsSel.addEventListener('change', () => { save('units', unitsSel.value); draw(); });
    pathSel.addEventListener('change', () => { save('path', pathSel.value); draw(); });
    linesSel.addEventListener('change', () => { save('lines', linesSel.value); draw(); });
    map.on('zoomend', () => { if (linesSel.value === 'new' && dotScale(map.getZoom()) !== drawnScale) draw(); });
    setInterval(draw, 15000);   // ages the fresh markers and drops old ones

    const addSpot = (kind, raw) => { if (store.add(kind, raw)) scheduleDraw(); };

    // ---- Live feed ----
    const liveEl = $('live');
    let client = null, retryDelay = 5000, lastLive = 0, liveCount = 0;
    const showLive = () => {
        if (!client?.connected) return;
        const last = lastLive ? `last spot ${new Date(lastLive).toLocaleTimeString()}` : 'no spots yet';
        liveEl.innerHTML = `Live feed: <b>connected</b> · ${liveCount} live · ${last}` + heardText();
    };
    function connectLive() {
        client = mqtt.connect('wss://mqtt.pskreporter.info:1886', {
            clientId: `${app}-spotmap-${topicCall(CALL)}-${Math.random().toString(16).slice(2, 10)}`,
            keepalive: 60,
            reconnectPeriod: 0,   // reconnect is done by hand below, backing off gently
            connectTimeout: 20000,
        });
        client.on('connect', () => {
            retryDelay = 5000;
            client.subscribe(topicsFor(CALL));
            showLive();
        });
        client.on('message', (_topic, payload) => {
            let msg;
            try { msg = JSON.parse(new TextDecoder().decode(payload)); } catch { return; }
            const c = classifyMqtt(msg, CALL);
            if (!c) return;
            addSpot(c.kind, c.raw);
            lastLive = Date.now();
            liveCount++;
            showLive();
        });
        const retry = () => {
            if (!client) return;
            client.removeAllListeners();
            client.end(true);
            client = null;
            liveEl.textContent = `Live feed: disconnected, trying again in ${Math.round(retryDelay / 1000)} s`;
            setTimeout(connectLive, retryDelay);
            retryDelay = Math.min(retryDelay * 2, 120000);
        };
        client.on('close', retry);
        client.on('error', retry);
    }
    setInterval(showLive, 30000);

    // ---- Instant "I heard" from the app's own WSJT-X decodes ----
    // PSK Reporter gets WSJT-X's reports in batches a few minutes apart, so
    // with heardUrl the map takes "I heard" straight from the decodes as well.
    function heardText() {
        if (!useHeard) return '';
        return heardUp ? ` · ${esc(programName)} decodes: ${heardCount}` : ` · ${esc(programName)} decodes: not running`;
    }
    const heardWaiting = new Map();
    // grid '' with a country puts the station at the country's centre for
    // now; the real grid replaces it once known (a different sq, so the store
    // doesn't take it for a repeat).
    function addHeard(i, grid, country = null) {
        const added = store.add('iHeard', {
            sc: i.call, sl: grid, rc: CALL, rl: station.grid || '',
            f: i.f, md: i.md, rp: i.rp, t: i.t, st: i.st, to: i.to, sq: `ws${heardRun}.${i.seq}${country ? '~' : ''}`,
            ...(country ? { ll: [country.lat, country.lon], approx: country.name } : {}),
        });
        if (added) { if (country || !i.approxShown) heardCount++; scheduleDraw(); }
    }
    function stateText(s, st) {
        if (st === 'qso') return s.to ? `In QSO with ${s.to}` : 'In QSO';
        if (st === 'fin') return s.to ? `73 sent to ${s.to}` : '73 sent';
        if (st === 'you') return `Calling you (${CALL})`;
        return 'Calling CQ';
    }
    // The popup a station from the decodes gets on a click, with its Call button.
    function callPopup(spot, key, beam) {
        const s = store.byKind.iHeard.get(spot.call) ?? spot;
        const st = spotState(s, Date.now() / 1000);
        const call = esc(s.call);
        let body;
        if (st === 'qso') {
            body = `<p>${esc(stateText(s, st))}. Wait for its 73, then call.</p>`
                + `<button type="button" data-call="${call}">Call ${call} anyway</button>`;
        } else {
            const doing = st ? `<p>${esc(stateText(s, st))}.</p>` : `<p class="sm-popnote">Last decoded ${ago(s.t)}.</p>`;
            body = `${doing}<button type="button" data-call="${call}">Call ${call}</button>`;
        }
        const last = callMsgs.get(s.call);
        const note = last && Date.now() - last.t < 60000 ? last.text
            : `Like double-clicking its last decode in ${programName}: `
            + `${programName} then transmits if Enable Tx is on, or if its settings turn it on. `
            + `Double-clicking a station calls it straight away.`
            + (rotatorOn && turnOnCall && beam !== null ? ` Calling it turns the beam to ${beam}° too.` : '');
        return `<div class="sm-pop" data-pop="${call}" data-key="${esc(key)}"><p><b>${call}</b> · ${esc(s.band)} ${esc(s.mode)}${s.snr !== null ? ` · ${esc(s.snr)} dB` : ''}</p>${body}`
            + `<p class="sm-popnote" data-callmsg>${esc(note)}</p>${rotatorOn && beam !== null ? turnButtons(beam) : ''}</div>`;
    }
    // Turn rotator: shown only once a rotator port is set up (Settings,
    // Rotator tab), and it only turns when a button is pressed. Asked again
    // when this window comes back to the front, so a port just set up in
    // Settings (the Rotator link in the bar) is picked up.
    if (rotatorApi) {
        const checkRotator = () => fetch(`${rotatorApi}/status?peek=true`, { cache: 'no-store' })
            .then(r => r.ok ? r.json() : null)
            .then(st => { turnOnCall = !!st?.turnOnCall; const on = !!st?.port; if (on !== rotatorOn) { rotatorOn = on; scheduleDraw(); } })
            .catch(() => {});
        checkRotator();
        window.addEventListener('focus', checkRotator);
    }
    const turnMsgs = new Map();   // beam -> its last result, kept through redraws
    function turnButtons(beam) {
        const lp = (beam + 180) % 360;
        const last = turnMsgs.get(beam);
        return `<p class="sm-turn"><button type="button" data-turn="${beam}">Turn rotator to ${beam}° ${compassPoint(beam)}</button>`
            + `<button type="button" data-turn="${lp}">Long path ${lp}°</button></p>`
            + `<p class="sm-popnote" data-turnmsg>${last && Date.now() - last.t < 60000 ? esc(last.text) : ''}</p>`;
    }
    function turnPopup(s, key, beam, approx) {
        const where = approx ? `<p class="sm-popnote">Approximate heading: ${esc(s.approx)} (from the callsign).</p>` : '';
        return `<div class="sm-pop" data-key="${esc(key)}"><p><b>${esc(s.call)}</b> · ${esc(s.band)} ${esc(s.mode)}</p>${where}${turnButtons(beam)}</div>`;
    }
    // A click on empty map: Turn buttons for the heading to that point. A
    // click that only closes an open popup does just that.
    map.on('click', e => {
        if (!rotatorOn || !home || performance.now() - lastPopupClose < 300) return;
        const p = e.latlng.wrap();
        L.popup({ maxWidth: 280 }).setLatLng(e.latlng).setContent(pointPopup([p.lat, p.lng])).openOn(map);
    });
    // A place with no station on it: where it is, and its Turn buttons.
    function pointPopup(ll) {
        if (!rotatorOn || !home) return '';
        const [la, lo] = ll;
        const beam = bearingDeg(home, ll);
        const lat = `${Math.abs(la).toFixed(1)}°${la >= 0 ? 'N' : 'S'}`, lon = `${Math.abs(lo).toFixed(1)}°${lo >= 0 ? 'E' : 'W'}`;
        const km = formatDistance(distanceKm(home, ll), unitsSel.value === 'mi');
        return `<div class="sm-pop" data-key="point"><p><b>${locatorAt(la, lo, 4)}</b> · ${lat} ${lon} · ${km}</p>`
            + `<p class="sm-popnote">Beam ${beam}° ${compassPoint(beam)} from you.</p>${turnButtons(beam)}</div>`;
    }
    async function turnRotator(btn) {
        const deg = Number(btn.dataset.turn);
        const pop = btn.closest('.sm-pop');
        const say = text => {
            turnMsgs.set(Number(pop?.querySelector('button[data-turn]')?.dataset.turn), { text, t: Date.now() });
            const m = pop?.querySelector('[data-turnmsg]');
            if (m) m.textContent = text;
        };
        say('Turning…');
        try {
            const r = await fetch(`${rotatorApi}/turn`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ bearing: deg }) });
            const d = await r.json().catch(() => ({}));
            say(r.ok ? `Rotator turning to ${deg}°. Watch it on the Rotator page.` : (d.error || 'The rotator could not be turned.'));
        } catch {
            say('Could not reach the app.');
        }
    }
    // Asks the program to answer a station: from the Call button, or a
    // double-click on its dot or its row. The answer shows in its popup.
    let calling = false;
    const callMsgs = new Map();   // call -> its last result, kept through redraws
    async function sendCall(call) {
        if (!useCall || calling) return;
        calling = true;
        // The newest popup for this station: a closing one can still be fading out.
        const pop = () => [...root.querySelectorAll('.sm-pop')].filter(p => p.dataset.pop === call).at(-1);
        const say = text => {
            callMsgs.set(call, { text, t: Date.now() });
            const m = pop()?.querySelector('[data-callmsg]');
            if (m) m.textContent = text;
        };
        const btn = pop()?.querySelector('button[data-call]');
        if (btn) btn.disabled = true;
        say(`Sending to ${programName}…`);
        try {
            const r = await fetch(callUrl, {
                method: 'POST', headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ call }),
            });
            const d = await r.json().catch(() => ({}));
            const sent = `Sent to ${programName}. If it doesn't start calling ${call}, its Band Activity may no longer have that decode: double-click it there instead.`;
            say(r.ok ? sent : `Not sent: ${d.error || r.status}`);
            if (r.ok) {
                const turned = await turnForCall(call);
                if (turned) say(`${turned} ${sent}`);
            }
        } catch {
            say('Not sent: no answer.');
        }
        setTimeout(() => {
            calling = false;
            const b = pop()?.querySelector('button[data-call]');
            if (b) b.disabled = false;
        }, 3000);
    }
    // With "Turn the beam when I call a station" ticked: the rotator goes to
    // the station's short-path heading. Returns what to tell the operator, or
    // '' when the box isn't ticked, there's no rotator or no heading.
    async function turnForCall(call) {
        if (!rotatorApi || !rotatorOn || !turnOnCall) return '';
        const beam = callBeams.get(call);
        if (beam === undefined) return '';
        try {
            const r = await fetch(`${rotatorApi}/turn`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ bearing: beam }) });
            const d = await r.json().catch(() => ({}));
            return r.ok ? `Turning the beam to ${beam}° ${compassPoint(beam)}.` : `Beam not turned: ${d.error || r.status}.`;
        } catch {
            return 'Beam not turned: no answer from the app.';
        }
    }
    // Popups stop clicks bubbling, so this listens on the way down.
    root.addEventListener('click', e => {
        const btn = e.target.closest?.('button[data-call]');
        if (btn) sendCall(btn.dataset.call);
        const turn = e.target.closest?.('button[data-turn]');
        if (turn && rotatorOn) turnRotator(turn);
        const to = e.target.closest?.('button[data-tune]');
        if (to && tune) tuneTo(to);
    }, true);
    async function pollHeard() {
        try {
            const r = await fetch(`${heardUrl}?since=${heardSeq}`, { cache: 'no-store' });
            if (!r.ok) throw new Error(r.status);
            const d = await r.json();
            heardUp = !!d.connected;
            if (d.seq < heardSeq) { heardSeq = 0; heardRun++; return; }   // the app restarted: start again
            // A station whose grid WSJT-X hasn't heard yet goes on at its
            // country's centre (from the callsign), and waits here until a
            // spot from PSK Reporter (either kind) shows where it really is.
            for (const i of d.items ?? []) {
                if (i.grid) { heardWaiting.delete(i.call); addHeard(i, i.grid); continue; }
                const grid = store.gridFor(i.call);
                if (grid) { heardWaiting.delete(i.call); addHeard(i, grid); continue; }
                heardWaiting.set(i.call, i);
                const country = countryFor(i.call);
                if (country) { addHeard(i, '', country); i.approxShown = true; }
            }
            const now = Date.now() / 1000;
            for (const [call, i] of heardWaiting) {
                const grid = store.gridFor(call);
                if (grid) { heardWaiting.delete(call); addHeard(i, grid); }
                else if (now - i.t > 3600) heardWaiting.delete(call);
            }
            heardSeq = d.seq;
        } catch {
            heardUp = false;
        }
        showLive();
    }
    if (useHeard) { pollHeard(); setInterval(pollHeard, HEARD_POLL_MS); }
    connectLive();

    let rbnStationsOn = false;
    const showRbnCredit = () => { $('rbnCredit').hidden = !rbnOn && !rbnStationsOn; };

    // ---- Stations calling CQ on the Reverse Beacon Network ----
    // The spots of the DX Spots list, with its filters, but their own switch.
    if (rbnStationsUrl) {
        const btn = $('rbnStBtn');
        let state = null, shown = 0, asked = 0;
        const say = text => { $('rbnStText').textContent = text; $('rbnSt').hidden = !text; };
        rbnShown = n => { shown = n; if (state) say(rbnStationsText(state, n)); };
        const take = d => {
            state = d;
            rbnStationsOn = !!d.enabled;
            btn.hidden = $('rbnColour').hidden = false;
            btn.setAttribute('aria-pressed', String(rbnStationsOn));
            showRbnCredit();
            const had = rbnItems.length;
            rbnItems = d.enabled ? d.items ?? [] : [];
            if (had || rbnItems.length) scheduleDraw();
            say(rbnStationsText(d, shown));
        };
        const poll = async () => {
            const mine = ++asked;      // an answer from before a click must not undo it
            try {
                const r = await fetch(rbnStationsUrl, { cache: 'no-store' });
                if (!r.ok) throw new Error(r.status);
                const d = await r.json();
                if (mine === asked) take(d);
            } catch {
                if (rbnStationsOn) { state = { enabled: true, status: 'disconnected', detail: 'no answer from the app' }; say(rbnStationsText(state, shown)); }
            }
        };
        btn.addEventListener('click', async () => {
            btn.disabled = true;
            asked++;
            try {
                const r = await fetch(rbnStationsUrl, {
                    method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ enabled: !rbnStationsOn, callsign: CALL }),
                });
                if (!r.ok) throw new Error(r.status);
                await poll();
            } catch {
                say('RBN stations: that could not be saved.');
            } finally { btn.disabled = false; }
        });
        poll();
        setInterval(poll, RBN_STATIONS_POLL_MS);
    }

    // ---- Who heard me on the Reverse Beacon Network (CW and RTTY) ----
    // The app's own connection and switch, so it is on or off in every browser.
    if (rbnUrl) {
        const btn = $('rbnBtn'), text = $('rbn');
        // pass goes up at each switch-on: the reports are read again, and the
        // store must not take them for ones already seen.
        let rbnSeq = 0, rbnRun = '', pass = 0, busy = false;
        const setText = s => {
            const t = rbnHeardText(s, [...store.byKind.heardMe.values()].filter(x => x.rbn).length);
            if (text.textContent !== t) text.textContent = t;
            text.hidden = !t;
        };
        const show = on => {
            btn.hidden = false;
            btn.setAttribute('aria-pressed', String(on));
            if (on === rbnOn) return;
            rbnOn = on;
            showRbnCredit();
            rbnSeq = 0;
            pass++;
            if (!on) store.dropRbn();
            scheduleDraw();
        };
        const pollRbn = async () => {
            if (busy) return;
            busy = true;
            try {
                const r = await fetch(`${rbnUrl}?call=${encodeURIComponent(CALL)}&since=${rbnSeq}`, { cache: 'no-store' });
                if (!r.ok) throw new Error(r.status);
                const d = await r.json();
                show(!!d.enabled);
                if (d.run !== rbnRun) {   // the app restarted: its numbers begin again
                    const again = rbnSeq > 0;
                    rbnRun = d.run;
                    if (again) { rbnSeq = 0; return; }
                }
                if (d.enabled) {
                    for (const i of d.items ?? []) addSpot('heardMe', fromRbn(i, CALL, station.grid, `${rbnRun}.${pass}`));
                    rbnSeq = d.seq;
                }
                setText(d);
            } catch {
                if (rbnOn) setText({ enabled: true, status: 'disconnected', detail: 'no answer from the app' });
            } finally { busy = false; }
        };
        btn.addEventListener('click', async () => {
            const on = !rbnOn;
            btn.disabled = true;
            try {
                const r = await fetch(rbnUrl, {
                    method: 'PUT', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ enabled: on, callsign: CALL }),
                });
                if (!r.ok) throw new Error(r.status);
                show(on);
                await pollRbn();
            } catch {
                text.textContent = 'RBN: that could not be saved.';
                text.hidden = false;
            } finally { btn.disabled = false; }
        });
        pollRbn();
        setInterval(pollRbn, RBN_POLL_MS);
    }

    // ---- History at start-up (PSK Reporter query API, JSONP) ----
    let seq = 0;
    const jsonp = url => new Promise((resolve, reject) => {
        const name = 'rwcSpotMapCb' + (++seq);
        const s = document.createElement('script');
        const timer = setTimeout(() => { cleanup(); reject(new Error('timed out')); }, 60000);
        function cleanup() { clearTimeout(timer); delete window[name]; s.remove(); }
        window[name] = data => { cleanup(); resolve(data); };
        s.onerror = () => { cleanup(); reject(new Error('network error')); };
        s.src = url + '&callback=' + name;
        document.head.append(s);
    });
    const historyEl = $('history');
    const done = {};
    async function loadHistory(kind) {
        const who = kind === 'heardMe' ? 'senderCallsign' : 'receiverCallsign';
        const label = kind === 'heardMe' ? 'heard me' : 'I heard';
        try {
            const data = await jsonp(`https://retrieve.pskreporter.info/query?${who}=${encodeURIComponent(CALL)}`
                + '&flowStartSeconds=-86400&rronly=1&noactive=1');
            if (data?.message && !data.receptionReport) {
                done[kind] = `${label} not loaded (PSK Reporter: ${data.message})`;
            } else {
                // The search part says when PSK Reporter last saw the callsign, even
                // when it sends no reports: used by the "No spots yet" notice.
                let search = data?.[kind === 'heardMe' ? 'senderSearch' : 'receiverSearch'];
                if (search && !Array.isArray(search)) search = [search];
                const seen = Number(search?.[0]?.recentFlowStartSeconds);
                if (seen) empty.heardAt[kind] = seen;
                let reports = data?.receptionReport ?? [];
                if (!Array.isArray(reports)) reports = [reports];
                for (const r of reports) addSpot(kind, fromReceptionReport(r));
                done[kind] = `${label} ${reports.length}`;
            }
        } catch (e) {
            done[kind] = `${label} not loaded (${e.message})`;
        }
        historyEl.textContent = 'Earlier spots from PSK Reporter history (24 h, live ones not counted): ' + Object.values(done).join(', ')
            + (done.iHeard ? '' : '; "I heard" loads in a few minutes');
        empty.asked++;
        showEmpty(Date.now() / 1000);
        historyEl.title = 'PSK Reporter allows about one history query every 5 minutes, so the two halves load 5.5 minutes apart.';
    }
    historyEl.textContent = 'History: loading…';
    loadHistory('heardMe');
    setTimeout(() => loadHistory('iHeard'), HISTORY_GAP_MS);
    draw();
}
