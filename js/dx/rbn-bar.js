// Radio Web Control - Reverse Beacon Network switch and filters
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy. Served at /js/dx/rbn-bar.js.
//
// The strip under the DX Spots title. The feed and its filters are the app's
// (GET and PUT /api/dxcluster/rbn), the same in every browser; "On the
// spectrum" is this browser's own. DxSpotsPanel puts it in.

import { rbnOnSpectrum, setRbnOnSpectrum, onRbnSpectrumChange } from './rbn-spots.js';

const CONTINENTS = [['', 'All continents'], ['EU', 'Europe'], ['NA', 'North America'], ['SA', 'South America'],
    ['AF', 'Africa'], ['AS', 'Asia'], ['OC', 'Oceania']];
const DEFAULT_MILES = 100;
const POLL_MS = 5000;

/** What the strip says about the feed. */
export function rbnStatusText(s) {
    if (!s?.enabled) return s?.onMap ? 'These filters are for RBN stations on the Spot Map.' : '';
    if (!s.callsign) return 'Type your callsign to log in to the Reverse Beacon Network.';
    if (s.nearMiles > 0 && !s.grid) return 'Type your grid square for Near me.';
    if (s.nearMiles > 0 && !s.knownSkimmers) return 'Reading where the receivers are…';
    if (s.nearMiles > 0 && !s.nearSkimmers) return `No receivers within ${s.nearMiles} miles. Try a larger distance.`;
    const near = s.nearMiles > 0 ? `, ${s.nearSkimmers} receiver${s.nearSkimmers === 1 ? '' : 's'} near you` : '';
    switch (s.status) {
        case 'connected':    return `Connected${near}`;
        case 'connecting':   return 'Connecting…';
        case 'disconnected': return `Not connected${s.detail ? `: ${s.detail}` : ''}. Trying again shortly.`;
        default:             return 'Starting…';
    }
}

const HTML = `
<div class="form-check form-switch mb-0" title="Stations calling CQ on CW and RTTY, as heard by the Reverse Beacon Network's automatic receivers round the world">
  <input class="form-check-input" type="checkbox" role="switch" id="rbnEnabledChk">
  <label class="form-check-label" for="rbnEnabledChk">RBN spots</label>
</div>
<div class="d-flex flex-wrap align-items-center gap-2" id="rbnFilters" hidden>
  <div class="form-check form-switch mb-0">
    <input class="form-check-input" type="checkbox" role="switch" id="rbnSpectrumChk">
    <label class="form-check-label" for="rbnSpectrumChk">On the spectrum</label>
  </div>
  <select id="rbnContinentSel" class="form-select form-select-sm w-auto" aria-label="RBN continent">
    ${CONTINENTS.map(([v, t]) => `<option value="${v}">${t}</option>`).join('')}
  </select>
  <select id="rbnContinentOfSel" class="form-select form-select-sm w-auto" aria-label="What the continent is of" hidden>
    <option value="station">where the station is</option>
    <option value="skimmer">where it was heard</option>
  </select>
  <div class="form-check mb-0" title="Only stations taking part in the World Wide Award, 1 to 31 January">
    <input class="form-check-input" type="checkbox" id="rbnWwaChk">
    <label class="form-check-label" for="rbnWwaChk">WWA only</label>
  </div>
  <div class="form-check mb-0" title="Only stations heard by a receiver close to you, so you are likely to hear them too">
    <input class="form-check-input" type="checkbox" id="rbnNearChk">
    <label class="form-check-label" for="rbnNearChk">Near me</label>
  </div>
  <span id="rbnNearBox" class="d-flex align-items-center gap-1" hidden>
    <label for="rbnMilesInput">within</label>
    <input id="rbnMilesInput" type="number" min="1" max="6000" step="10" class="form-control form-control-sm" style="width:5.5em">
    <span>miles of</span>
    <input id="rbnGridInput" type="text" maxlength="6" placeholder="grid" autocomplete="off" class="form-control form-control-sm" style="width:6em" aria-label="Your grid square">
  </span>
  <input id="rbnCallInput" type="text" maxlength="15" placeholder="your callsign" autocomplete="off" class="form-control form-control-sm" style="width:9em" aria-label="Your callsign" hidden>
  <small id="rbnStatus" style="color:#bbb" role="status"></small>
</div>`;

/** Puts the strip under the dialog's header. reload() is called after a change of filter. */
export function mountRbnBar(dialog, reload) {
    const header = dialog.querySelector('.dxs-header');
    if (!header || dialog.querySelector('#rbnBar')) return;
    const bar = document.createElement('div');
    bar.id = 'rbnBar';
    bar.className = 'd-flex flex-wrap align-items-center gap-3 px-3 py-2 small';
    bar.style.borderBottom = '1px solid #444';
    bar.innerHTML = HTML;
    header.after(bar);
    const el = id => bar.querySelector('#' + id);

    let state = null;
    let saving = false;

    function show(s) {
        state = s;
        const put = (box, key, v) => { if (document.activeElement !== box) box[key] = v; };
        el('rbnEnabledChk').checked = !!s.enabled;
        // The Spot Map's RBN stations go through the same filters, with a switch of their own.
        el('rbnFilters').hidden = !s.enabled && !s.onMap;
        el('rbnSpectrumChk').parentElement.hidden = !s.enabled;
        put(el('rbnContinentSel'), 'value', s.continent ?? '');
        put(el('rbnContinentOfSel'), 'value', s.continentOfSkimmer ? 'skimmer' : 'station');
        el('rbnContinentOfSel').hidden = !s.continent;
        el('rbnWwaChk').checked = !!s.wwaOnly;
        el('rbnNearChk').checked = s.nearMiles > 0;
        el('rbnNearBox').hidden = !(s.nearMiles > 0);
        put(el('rbnMilesInput'), 'value', s.nearMiles || DEFAULT_MILES);
        put(el('rbnGridInput'), 'value', s.grid || '');
        // d-flex beats the hidden attribute, so say it in both.
        for (const id of ['rbnFilters', 'rbnNearBox']) el(id).classList.toggle('d-flex', !el(id).hidden);
        el('rbnCallInput').hidden = !!s.callsign;
        const text = rbnStatusText(s);
        if (el('rbnStatus').textContent !== text) el('rbnStatus').textContent = text;
    }

    async function load() {
        if (saving) return;
        try {
            const r = await fetch('/api/dxcluster/rbn', { cache: 'no-store' });
            if (r.ok && !saving) show(await r.json());
        } catch { /* host gone; the next poll tries again */ }
    }

    async function save(change) {
        if (!state) return;
        const next = { ...state, ...change };
        saving = true;
        el('rbnStatus').textContent = 'Saving…';
        try {
            const r = await fetch('/api/dxcluster/rbn', {
                method: 'PUT', headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({
                    enabled: !!next.enabled, continent: next.continent ?? '', continentOfSkimmer: !!next.continentOfSkimmer,
                    wwaOnly: !!next.wwaOnly, nearMiles: next.nearMiles | 0, grid: next.grid ?? '', callsign: next.newCallsign ?? '',
                }),
            });
            if (!r.ok) throw new Error(String(r.status));
            show(await r.json());
            reload();
        } catch {
            show(state);
            el('rbnStatus').textContent = 'That could not be saved.';
        } finally { saving = false; }
    }

    const on = (id, change) => el(id).addEventListener('change', () => save(change(el(id))));
    on('rbnEnabledChk', c => ({ enabled: c.checked }));
    on('rbnContinentSel', c => ({ continent: c.value }));
    on('rbnContinentOfSel', c => ({ continentOfSkimmer: c.value === 'skimmer' }));
    on('rbnWwaChk', c => ({ wwaOnly: c.checked }));
    // WSJT-X knows the operator's grid square: offer that the first time.
    on('rbnNearChk', c => ({ nearMiles: c.checked ? +el('rbnMilesInput').value || DEFAULT_MILES : 0,
                             grid: state?.grid || state?.suggestedGrid || '' }));
    on('rbnMilesInput', c => ({ nearMiles: Math.max(1, +c.value || DEFAULT_MILES) }));
    on('rbnGridInput', c => ({ grid: c.value.trim() }));
    on('rbnCallInput', c => ({ newCallsign: c.value.trim() }));

    const spectrum = el('rbnSpectrumChk');
    spectrum.checked = rbnOnSpectrum();
    spectrum.addEventListener('change', () => setRbnOnSpectrum(spectrum.checked));
    onRbnSpectrumChange(v => { spectrum.checked = v; });

    load();
    setInterval(() => { if (dialog.open && !document.hidden) load(); }, POLL_MS);
}
