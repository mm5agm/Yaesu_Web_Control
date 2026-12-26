// Radio Web Control - first-run setup wizard page
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.
//
// One question at a time: radio, port, baud rate, a connection test, band
// plan, and the SWR above which the app turns transmit off. The radio choices are saved when the test step is left (or the test
// is run), the band plan when its step is left. Nothing here transmits: the
// test is the app's own Test Connection, which only reads the radio's ID.
//
// An app that passes options.extras gets three more parts after the band
// plan: About you (callsign and grid), a page of tick boxes (What else do you
// want to use?), and one short page for each feature ticked. Each feature
// page saves only its own fields, to the app's api/setup-wizard/extras/<id>,
// which accepts only those. The Done page lists what was set up, with links.

import { STEPS, STEP_TITLES, nextStep, canAdvance, orderPorts, suggestedPort, suggestedBaud, labelOf,
    buildSteps, extraOf, cleanCallsign, cleanGrid, cleanSwrLimit, SWR_STOP } from './setup-wizard-data.js';
import { mountRadioSetupCheck } from './radio-setup-check.js';

const CSS = `
:root { color-scheme: dark; }
body { margin: 0; background: #111; color: #eee; font: 16px/1.45 system-ui, "Segoe UI", sans-serif; }
.sw { max-width: 680px; margin: 0 auto; padding: 20px 16px; }
.sw h1 { font-size: 1.4rem; margin: 0 0 4px; }
.sw .steps { color: #999; font-size: .9rem; margin-bottom: 16px; }
.sw .steps b { color: #eee; }
.sw h2 { font-size: 1.15rem; margin: 0 0 10px; }
.sw .card { background: #1a1a1a; border: 1px solid #333; border-radius: 8px; padding: 16px; }
.sw .opts { display: flex; flex-direction: column; gap: 6px; margin: 8px 0; }
.sw .opt { display: flex; gap: 10px; align-items: flex-start; padding: 8px 10px; border: 1px solid #333; border-radius: 6px; cursor: pointer; }
.sw .opt:hover { border-color: #555; }
.sw .opt input { margin-top: 4px; }
.sw .opt small { display: block; color: #aaa; }
.sw .opt.star { border-color: #2d6bb5; }
.sw .opt input { accent-color: #4a90e2; }
.sw .opt:has(input:checked) { border-color: #4a90e2; background: #1d2a3a; }
.sw select { background: #1d1d1d; color: #eee; border: 1px solid #444; border-radius: 6px; padding: 6px 8px; font: inherit; }
.sw .help { color: #aaa; font-size: .92rem; margin: 8px 0 0; }
.sw .hint { color: #7fd17f; margin: 8px 0 0; }
.sw .result { margin-top: 12px; padding: 8px 12px; border-radius: 6px; min-height: 1.4em; }
.sw .result.ok { background: #143a14; border: 1px solid #2f8a2f; }
.sw .result.bad { background: #3a2a10; border: 1px solid #a07020; }
.sw .nav { display: flex; justify-content: space-between; gap: 10px; margin-top: 16px; }
.sw button, .sw a.btn { background: #1f4f8a; color: #eee; border: 1px solid #2d6bb5; border-radius: 6px; padding: 8px 16px; cursor: pointer; font: inherit; text-decoration: none; }
.sw button.plain { background: #222; border-color: #444; }
.sw button:disabled { opacity: .45; cursor: default; }
.sw dl { display: grid; grid-template-columns: max-content 1fr; gap: 4px 14px; margin: 8px 0; }
.sw dt { color: #aaa; }
.sw dd { margin: 0; }
.sw .field { margin: 10px 0; }
.sw .field > label { display: block; margin-bottom: 4px; }
.sw .field input[type=text], .sw .field input[type=number] { background: #1d1d1d; color: #eee; border: 1px solid #444; border-radius: 6px; padding: 6px 8px; font: inherit; width: 100%; max-width: 360px; box-sizing: border-box; }
.sw .field select { width: 100%; max-width: 520px; }
.sw .field .check { display: flex; gap: 10px; align-items: flex-start; cursor: pointer; }
.sw .field .check input { margin-top: 4px; accent-color: #4a90e2; }
.sw .install { margin: 0 0 12px; padding: 10px 14px; border-radius: 6px; background: #3a2a10; border: 2px solid #e0a030; }
.sw .install strong { display: block; color: #ffc861; font-size: 1.05rem; margin-bottom: 4px; }
.sw .install p { margin: 0; }
.sw .opt small.needs, .sw p.needs { color: #ffc861; }
.sw .done small.needs { color: #ffc861; }
.sw p.howtitle { margin: 12px 0 0; font-weight: 600; }
.sw ol.how { margin: 8px 0; padding-left: 22px; }
.sw ol.how li { margin: 3px 0; }
.sw code { background: #222; padding: 1px 5px; border-radius: 4px; }
.sw .links { display: flex; flex-wrap: wrap; gap: 6px 14px; margin: 8px 0 0; }
.sw .links a { color: #8fc1ff; }
.sw ul.done { list-style: none; padding: 0; margin: 8px 0; }
.sw ul.done li { padding: 8px 0; border-top: 1px solid #2a2a2a; }
.sw ul.done li small { display: block; color: #aaa; }
`;

// What the Spot Map, Callsign Lookup and Rotator pages remember about the
// operator in this browser (core/js/spotmap, callsign, rotator).
const STATION_KEY = 'spotmap.station';
const HOME_KEY = 'callsign.home';
function readStore(key, fallback) {
    try { const v = localStorage.getItem(key); return v === null ? fallback : JSON.parse(v); } catch { return fallback; }
}
function writeStore(key, value) {
    try { localStorage.setItem(key, JSON.stringify(value)); } catch { /* private mode: not remembered */ }
}

function el(tag, attrs = {}, ...kids) {
    const e = document.createElement(tag);
    for (const [k, v] of Object.entries(attrs)) {
        if (v === undefined || v === null || v === false) continue;
        if (k === 'class') e.className = v;
        else if (k === 'text') e.textContent = v;
        else if (k.startsWith('on')) e.addEventListener(k.slice(2), v);
        else e.setAttribute(k, v === true ? '' : v);
    }
    e.append(...kids.filter(k => k !== null && k !== undefined && k !== false));
    return e;
}

/**
 * Draws the setup wizard into root.
 * options.api          the app's wizard API: GET state, POST radio, POST band-plan, POST swr-stop
 * options.portsApi     the app's port list ({ ports, details? })
 * options.testApi      the app's Test Connection (POST, answers { success, message })
 * options.appName      "Yaesu Web Control"
 * options.models       [{ value, label, note? }]
 * options.bauds        [{ value, label }]
 * options.bandPlans    [{ value, label }]
 * options.baudFor      { model: baud } suggested rate per radio
 * options.baudFallback rate for a radio not in baudFor
 * options.baudNote     (model) => text under the baud box, or ''
 * options.portHelp     text under the port list
 * options.catRole / options.standardRole   port roles from portsApi details
 * options.findRadio    optional async () => { radioModel?, serialPort?, baudRate?, message }
 * options.swrNote      optional text, or (model) => text, under the SWR step
 * options.doneHref     where Finish goes
 * options.settingsHref the Settings page, for the Done page
 * options.extras       optional [{ id, label, note, install, intro, fields, how, links, isOn }]:
 *     install { title, text, short, links: [{ href, label }] } for a feature that needs
 *             another program: a warning box at the top of its page saying the user
 *             downloads, installs and sets it up themselves (the app never does);
 *             short is repeated on the extras list and the Done page
 *     fields  [{ key, label, type: 'checkbox'|'text'|'number'|'select', help,
 *               options: [{ value, label }] or list: a name in the state's lists,
 *               placeholder }] - saved by POST api/extras/<id>; none = links only
 *     how     [text] numbered steps the user does in the other program or on the radio
 *     links   [{ href, label }] shown on the page and on the Done page
 *     isOn    (values) => true if the feature is already set up (pre-ticks it)
 *   GET api/extras answers { values: { key: value }, lists: { name: [{ value, label }] } };
 *   POST api/you { callsign } saves the callsign the app logs in with;
 *   POST api/extras/<id> answers { success, message } or { success: false, error }.
 *
 * POST radio answers { saved, changed, restartNeeded, notReady? }: notReady is
 * shown as the test result, without testing, when the app won't open the port yet.
 */
export function startSetupWizard(root, options = {}) {
    const o = Object.assign({
        api: '/api/setup-wizard', portsApi: '/api/ports', testApi: '', appName: '',
        models: [], bauds: [], bandPlans: [], baudFor: {}, baudFallback: 0,
        baudNote: () => '', portHelp: '', catRole: '', standardRole: '', findRadio: null, doneHref: '/',
        settingsHref: '/Settings', extras: [],
    }, options);
    const extras = Array.isArray(o.extras) ? o.extras.filter(x => x && x.id) : [];
    document.head.append(el('style', { text: CSS }));

    const choice = { radioModel: '', serialPort: '', baudRate: 0, bandPlan: '', swrStopEnabled: true, swrStopLimit: SWR_STOP.suggested, callsign: '', grid: '' };
    const ticked = new Set();    // extras ticked on the extras step
    let values = {};             // the extras' field values, from GET api/extras then as typed
    let lists = {};              // option lists for select fields, from GET api/extras
    const results = {};          // id -> { success, message } once a feature page is saved
    let steps = buildSteps(extras, []);
    const refreshSteps = () => { steps = buildSteps(extras, [...ticked]); };
    let saved = { radioModel: '', serialPort: '', baudRate: 0, bandPlan: '', firstRun: false };
    let step = 'radio';
    let radioSaved = false;      // the current radio/port/baud are on disk
    let restartNeeded = false;
    let notReady = '';           // the app's reason the radio can't be opened yet, from the save
    let testResult = null;       // { success, message }
    let ports = [];

    const wrap = el('div', { class: 'sw' });
    root.append(wrap);

    const json = async (url, init) => {
        const r = await fetch(url, init);
        const body = await r.json().catch(() => ({}));
        if (!r.ok) throw new Error(body.error || `${r.status} ${r.statusText}`);
        return body;
    };
    const post = (url, body) => json(url, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(body ?? {}) });

    function set(key, value) {
        if (choice[key] === value) return;
        choice[key] = value;
        if (key !== 'bandPlan') { radioSaved = false; testResult = null; notReady = ''; }
        if (key === 'radioModel') choice.baudRate = suggestedBaud(value, { savedModel: saved.radioModel, savedBaud: saved.baudRate, baudFor: o.baudFor, fallback: o.baudFallback });
    }

    function choices(name, list, current, onPick) {
        return el('div', { class: 'opts', role: 'radiogroup' }, ...list.map((x, i) => {
            const id = `${name}${i}`;
            const input = el('input', { type: 'radio', name, id, value: x.value, checked: String(x.value) === String(current) });
            input.addEventListener('change', () => { onPick(x.value); render(); });
            return el('label', { class: 'opt' + (x.star ? ' star' : ''), for: id }, input,
                el('span', {}, x.label, x.note ? el('small', { text: x.note }) : null));
        }));
    }

    async function loadPorts() {
        try {
            const data = await json(o.portsApi);
            ports = orderPorts(data.ports, data.details, { catRole: o.catRole, standardRole: o.standardRole });
        } catch { ports = []; }
        if (!choice.serialPort || !ports.some(p => p.port === choice.serialPort)) {
            const pick = suggestedPort(ports, choice.serialPort || saved.serialPort);
            if (pick) set('serialPort', pick);
        }
    }

    async function saveRadio() {
        if (radioSaved) return;
        const r = await post(`${o.api}/radio`, { radioModel: choice.radioModel, serialPort: choice.serialPort, baudRate: Number(choice.baudRate) });
        radioSaved = true;
        restartNeeded = restartNeeded || !!r.restartNeeded;
        notReady = r.notReady || '';
    }

    async function runTest(result, button) {
        button.disabled = true;
        result.className = 'result';
        result.textContent = 'Saving and testing…';
        try {
            await saveRadio();
            testResult = notReady ? { success: false, message: notReady }
                : o.testApi ? await post(o.testApi) : { success: true, message: 'Saved.' };
        } catch (e) {
            testResult = { success: false, message: e.message };
        }
        render();
    }

    async function go(dir) {
        const err = wrap.querySelector('.err');
        try {
            if (dir > 0 && step === 'test') await saveRadio();
            if (dir > 0 && step === 'band') await post(`${o.api}/band-plan`, { bandPlan: choice.bandPlan });
            if (dir > 0 && step === 'swr') {
                await post(`${o.api}/swr-stop`, { enabled: !!choice.swrStopEnabled, limit: cleanSwrLimit(choice.swrStopLimit) || SWR_STOP.suggested });
            }
            if (dir > 0 && step === 'you') await saveYou();
            const x = extraOf(step, extras);
            if (dir > 0 && x && (x.fields || []).length) {
                const r = await post(`${o.api}/extras/${encodeURIComponent(x.id)}`, fieldValues(x));
                if (r && r.success === false) throw new Error(r.error || 'Not saved.');
                results[x.id] = { success: true, message: r?.message || 'Saved.' };
            } else if (dir > 0 && x) {
                results[x.id] = { success: true, message: '' };
            }
        } catch (e) {
            if (err) err.textContent = e.message;
            return;
        }
        step = nextStep(step, dir, steps);
        if (step === 'port') await loadPorts();
        render();
        wrap.querySelector('input:checked, input, select, button.primary')?.focus();
    }

    // About you: the callsign and grid go where the Spot Map, Callsign Lookup
    // and Rotator pages look for them in this browser, and the callsign to the
    // app, which logs in to the DX cluster with it.
    async function saveYou() {
        const call = cleanCallsign(choice.callsign);
        const grid = cleanGrid(choice.grid);
        if (call) writeStore(STATION_KEY, { call, grid });
        if (grid) writeStore(HOME_KEY, grid);
        if (call) await post(`${o.api}/you`, { callsign: call });
    }

    // An error from the last Next goes as soon as the person changes a field,
    // so it never sits under choices that have put it right.
    function clearError() {
        const err = wrap.querySelector('.err');
        if (err) err.textContent = '';
    }

    function fieldValues(x) {
        const out = {};
        for (const f of x.fields || []) {
            const v = values[f.key];
            out[f.key] = f.type === 'checkbox' ? !!v : f.type === 'number' ? Number(v) || 0 : String(v ?? '');
        }
        return out;
    }

    function field(x, f) {
        const id = `sw_${x.id}_${f.key}`;
        const help = f.help ? el('small', { class: 'help', style: 'display:block; margin:2px 0 0', text: f.help }) : null;
        if (f.type === 'checkbox') {
            const input = el('input', { type: 'checkbox', id, checked: !!values[f.key] });
            input.addEventListener('change', () => { values[f.key] = input.checked; clearError(); });
            return el('div', { class: 'field' }, el('label', { class: 'check', for: id }, input, el('span', {}, f.label, help)));
        }
        let input;
        if (f.type === 'select') {
            const opts = Array.isArray(f.options) ? f.options : (lists[f.list] || []);
            const cur = String(values[f.key] ?? '');
            input = el('select', { id },
                el('option', { value: '', text: opts.length ? '(choose one)' : '(none found)' }),
                ...opts.map(op => el('option', { value: op.value, selected: String(op.value) === cur, text: op.label })));
            if (cur && !opts.some(op => String(op.value) === cur)) input.append(el('option', { value: cur, selected: true, text: cur + ' (not plugged in?)' }));
            input.addEventListener('change', () => { values[f.key] = input.value; clearError(); });
        } else {
            input = el('input', { type: f.type === 'number' ? 'number' : 'text', id, value: String(values[f.key] ?? ''),
                placeholder: f.placeholder || null, autocomplete: 'off', spellcheck: 'false' });
            input.addEventListener('input', () => { values[f.key] = input.value; clearError(); });
        }
        return el('div', { class: 'field' }, el('label', { for: id, text: f.label }), input, help);
    }

    const linkRow = links => (links || []).length
        ? el('div', { class: 'links' }, ...links.map(l => el('a', { href: l.href, target: l.href.startsWith('http') ? '_blank' : null, rel: l.href.startsWith('http') ? 'noopener' : null, text: l.label })))
        : null;

    // The warning for a feature that needs another program: the app never
    // downloads, installs or sets it up, and users have assumed it does.
    const installBox = i => i ? el('div', { class: 'install', role: 'note' },
        el('strong', { text: i.title || 'You install this program yourself' }),
        i.text ? el('p', { text: i.text }) : null,
        linkRow(i.links)) : null;

    function extraPage(x) {
        return [
            installBox(x.install),
            x.intro ? el('p', { text: x.intro }) : null,
            ...(x.fields || []).map(f => field(x, f)),
            (x.how || []).length ? el('p', { class: 'howtitle', text: x.install
                ? `Do these yourself, in the other program and on the radio. ${o.appName} does not change any other program’s settings.`
                : 'Do these yourself:' }) : null,
            (x.how || []).length ? el('ol', { class: 'how' }, ...x.how.map(t => el('li', { text: t }))) : null,
            linkRow(x.links),
        ];
    }

    function doneExtras() {
        const done = extras.filter(x => ticked.has(x.id));
        if (!done.length) return [];
        return [el('ul', { class: 'done' }, ...done.map(x => el('li', {},
            el('strong', { text: x.label }),
            results[x.id]?.message ? el('small', { text: results[x.id].message }) : null,
            x.install?.short ? el('small', { class: 'needs', text: x.install.short }) : null,
            linkRow(x.links))))];
    }

    function body() {
        const x = extraOf(step, extras);
        if (x) return extraPage(x);
        switch (step) {
            case 'you': {
                const call = el('input', { type: 'text', id: 'setupCallsign', value: choice.callsign, maxlength: '15', autocomplete: 'off', spellcheck: 'false', placeholder: 'e.g. G4ABC', style: 'text-transform:uppercase' });
                const grid = el('input', { type: 'text', id: 'setupGrid', value: choice.grid, maxlength: '6', autocomplete: 'off', spellcheck: 'false', placeholder: 'e.g. IO85', style: 'text-transform:uppercase' });
                const sync = () => { const n = wrap.querySelector('#setupNext'); if (n) n.disabled = !canAdvance(step, choice); };
                call.addEventListener('input', () => { choice.callsign = call.value; clearError(); sync(); });
                grid.addEventListener('input', () => { choice.grid = grid.value; clearError(); sync(); });
                return [
                    el('p', { text: 'Both are optional. The DX cluster logs you in with your callsign; the Spot Map, Callsign Lookup and Rotator pages use your grid square for distances and beam headings.' }),
                    el('div', { class: 'field' }, el('label', { for: 'setupCallsign', text: 'Your callsign' }), call),
                    el('div', { class: 'field' }, el('label', { for: 'setupGrid', text: 'Your grid square (4 or 6 characters)' }), grid),
                ];
            }
            case 'extras':
                return [
                    el('p', { text: 'Tick what you want, and the wizard shows a short page for each. Leave them all unticked to finish now. You can come back any time from the Setup wizard tab on Settings.' }),
                    extras.some(e => e.install) ? el('p', { class: 'help needs', text: `${o.appName} does not download or install other programs. Where a feature uses one, such as WSJT-X or a logger, you download it, install it and set it up yourself.` }) : null,
                    el('div', { class: 'opts' }, ...extras.map(e => {
                        const id = `setupExtra_${e.id}`;
                        const input = el('input', { type: 'checkbox', id, checked: ticked.has(e.id) });
                        input.addEventListener('change', () => {
                            if (input.checked) {
                                ticked.add(e.id);
                                // Ticking a feature means "I want it": its own on/off box starts ticked.
                                const first = (e.fields || [])[0];
                                if (first && first.type === 'checkbox' && !values[first.key]) values[first.key] = true;
                            } else ticked.delete(e.id);
                            refreshSteps(); render(); wrap.querySelector('#' + id)?.focus();
                        });
                        return el('label', { class: 'opt', for: id }, input, el('span', {}, e.label, e.note ? el('small', { text: e.note }) : null,
                            e.install?.short ? el('small', { class: 'needs', text: e.install.short }) : null));
                    })),
                ];
            case 'radio':
                return [el('p', { text: `Answer a few questions and ${o.appName} will be ready to use. You can change any of this later in Settings.` }),
                    choices('radio', o.models, choice.radioModel, v => set('radioModel', v))];
            case 'port': {
                const starred = ports.filter(p => p.star);
                const hint = starred.length === 1 ? `${starred[0].port} looks like your radio (★).`
                    : starred.length > 1 ? `${starred.map(p => p.port).join(' and ')} look like radios (★): one for each radio plugged in.` : '';
                const found = el('div', { class: 'result', role: 'status', 'aria-live': 'polite', hidden: true });
                const find = o.findRadio ? el('button', { type: 'button', class: 'plain', id: 'setupFindRadio', text: 'Find my radio' }) : null;
                find?.addEventListener('click', async () => {
                    find.disabled = true;
                    found.hidden = false; found.className = 'result'; found.textContent = 'Looking for the radio…';
                    try {
                        const r = await o.findRadio();
                        if (r?.radioModel) set('radioModel', r.radioModel);
                        if (r?.serialPort) set('serialPort', r.serialPort);
                        if (r?.baudRate) choice.baudRate = Number(r.baudRate);
                        await loadPorts();
                        render();
                        const again = wrap.querySelector('#setupFoundResult');
                        if (again) { again.hidden = false; again.className = 'result ' + (r?.serialPort ? 'ok' : 'bad'); again.textContent = r?.message || (r?.serialPort ? `Found on ${r.serialPort}.` : 'No radio answered.'); }
                    } catch (e) {
                        found.className = 'result bad'; found.textContent = e.message; find.disabled = false;
                    }
                });
                found.id = 'setupFoundResult';
                const refresh = el('button', { type: 'button', class: 'plain', id: 'setupRefreshPorts', text: 'Refresh' });
                refresh.addEventListener('click', async () => { await loadPorts(); render(); });
                return [
                    ports.length ? choices('port', ports, choice.serialPort, v => set('serialPort', v))
                        : el('p', { text: 'No serial ports found. Switch the radio on, check the USB cable, then press Refresh.' }),
                    hint ? el('p', { class: 'hint', text: hint }) : null,
                    el('div', { class: 'nav', style: 'justify-content:flex-start; margin-top:8px' }, refresh, find),
                    found,
                    o.portHelp ? el('p', { class: 'help', text: o.portHelp }) : null,
                ];
            }
            case 'baud': {
                const sel = el('select', { id: 'setupBaud', 'aria-label': 'Baud rate' },
                    ...o.bauds.map(b => el('option', { value: b.value, selected: Number(b.value) === Number(choice.baudRate), text: b.label })));
                sel.addEventListener('change', () => { set('baudRate', Number(sel.value)); render(); });
                const note = o.baudNote(choice.radioModel);
                return [el('p', { text: 'The same rate as the radio’s CAT rate menu.' }), sel, note ? el('p', { class: 'help', text: note }) : null];
            }
            case 'test': {
                const result = el('div', { class: 'result' + (testResult ? (testResult.success ? ' ok' : ' bad') : ''), role: 'status', 'aria-live': 'polite', text: testResult?.message || '' });
                const btn = el('button', { type: 'button', class: 'primary', id: 'setupTest', text: testResult ? 'Test again' : 'Save and test' });
                btn.addEventListener('click', () => runTest(result, btn));
                return [
                    el('dl', {},
                        el('dt', { text: 'Radio' }), el('dd', { text: labelOf(o.models, choice.radioModel) }),
                        el('dt', { text: 'Port' }), el('dd', { text: choice.serialPort }),
                        el('dt', { text: 'Baud rate' }), el('dd', { text: String(choice.baudRate) })),
                    el('p', { text: 'Switch the radio on, then test. This only asks the radio for its ID.' }),
                    btn, result,
                    testResult && !testResult.success ? el('p', { class: 'help', text: 'Go Back to try another port or baud rate, or press Next to carry on and sort it out later in Settings.' }) : null,
                ];
            }
            case 'band':
                return [el('p', { text: 'Sets the band edges and the CW, SSB, data and FT8 frequencies in the band lists.' }),
                    choices('band', o.bandPlans, choice.bandPlan, v => set('bandPlan', v))];
            case 'swr': {
                const on = el('input', { type: 'checkbox', id: 'setupSwrStop', checked: choice.swrStopEnabled });
                const limit = el('input', { type: 'number', id: 'setupSwrLimit', min: SWR_STOP.min, max: SWR_STOP.max, step: '0.1',
                    value: String(choice.swrStopLimit), disabled: !choice.swrStopEnabled, style: 'max-width:8em' });
                const sync = () => {
                    limit.disabled = !choice.swrStopEnabled;
                    clearError();
                    const n = wrap.querySelector('#setupNext'); if (n) n.disabled = !canAdvance(step, choice);
                };
                on.addEventListener('change', () => { choice.swrStopEnabled = on.checked; sync(); });
                limit.addEventListener('input', () => { choice.swrStopLimit = limit.value; sync(); });
                return [
                    el('p', { text: `A high SWR usually means a broken feeder, a disconnected antenna or the wrong band. ${o.appName} can turn transmit off when it sees one, whichever program is transmitting.` }),
                    el('div', { class: 'field' }, el('label', { class: 'check', for: 'setupSwrStop' }, on, el('span', { text: 'Stop transmitting when the SWR is too high' }))),
                    el('div', { class: 'field' }, el('label', { for: 'setupSwrLimit', text: 'Stop above this SWR (: 1)' }), limit,
                        el('small', { class: 'help', style: 'display:block; margin:2px 0 0', text: `I suggest ${SWR_STOP.suggested.toFixed(1)}. You can choose ${SWR_STOP.min} to ${SWR_STOP.max.toFixed(1)}. Set it higher if your antenna is normally near that.` })),
                    el('p', { class: 'help', text: 'It leaves the radio’s own antenna tuner alone, and any transmission with the power set to 10 W or less, so you can still tune up. It can’t release a microphone PTT or footswitch you are holding down, and it depends on the radio reporting its SWR, so keep the radio’s own protection as well.' }),
                    o.swrNote ? el('p', { class: 'help needs', text: typeof o.swrNote === 'function' ? o.swrNote(choice.radioModel) || '' : o.swrNote }) : null,
                ];
            }
            case 'done':
                return [
                    el('p', { text: `${o.appName} is set up.` }),
                    el('dl', {},
                        el('dt', { text: 'Radio' }), el('dd', { text: labelOf(o.models, choice.radioModel) }),
                        el('dt', { text: 'Port' }), el('dd', { text: `${choice.serialPort} at ${choice.baudRate}` }),
                        el('dt', { text: 'Band plan' }), el('dd', { text: labelOf(o.bandPlans, choice.bandPlan) }),
                        el('dt', { text: 'High SWR' }), el('dd', { text: choice.swrStopEnabled ? `Stop transmitting above ${(cleanSwrLimit(choice.swrStopLimit) || SWR_STOP.suggested).toFixed(1)} : 1` : 'Don’t stop transmitting' })),
                    restartNeeded ? el('p', { class: 'hint', text: `You changed the radio model: close ${o.appName} from its tray icon and start it again so every page uses the new radio.` }) : null,
                    o.radioSetupApi ? radioSetup() : null,
                    ...doneExtras(),
                    el('p', { class: 'help' }, 'Everything else is in ', el('a', { href: o.settingsHref, style: 'color:#8fc1ff', text: 'Settings' }), '.'),
                ];
        }
        return [];
    }

    // The radio's own menu settings, checked on the Done page (an app that has
    // the check passes options.radioSetupApi). Reads only, until a button is pressed.
    function radioSetup() {
        const host = el('div', { id: 'setupRadioCheck' });
        mountRadioSetupCheck(host, { api: o.radioSetupApi, auto: !restartNeeded });
        return el('div', { style: 'margin-top:14px' },
            el('h3', { style: 'font-size:1rem; margin:0 0 4px', text: 'The radio’s own settings' }),
            el('p', { class: 'help', text: `${o.appName} can check the radio’s menu settings that WSJT-X needs, and set them for you.` }),
            host);
    }

    function render() {
        const i = steps.indexOf(step);
        const back = el('button', { type: 'button', class: 'plain', id: 'setupBack', text: 'Back', disabled: i === 0 || step === 'done' });
        back.addEventListener('click', () => go(-1));
        let next;
        if (step === 'done') {
            next = el('a', { class: 'btn primary', id: 'setupFinish', href: o.doneHref, text: 'Open the radio page' });
        } else {
            const label = step === 'test' && !(testResult && testResult.success) ? 'Next (skip the test)' : 'Next';
            next = el('button', { type: 'button', class: 'primary', id: 'setupNext', text: label, disabled: !canAdvance(step, choice) });
            next.addEventListener('click', () => go(1));
        }
        wrap.replaceChildren(
            el('h1', { text: `Set up ${o.appName}` }),
            el('div', { class: 'steps', text: step === 'done' ? 'Done' : `Step ${i + 1} of ${steps.length - 1}` }),
            el('div', { class: 'card' }, el('h2', { text: extraOf(step, extras)?.label || STEP_TITLES[step] }), ...body()),
            el('div', { class: 'err', role: 'alert', style: 'color:#ffcc33; margin-top:8px; min-height:1.2em' }),
            el('div', { class: 'nav' }, back, next));
    }

    (async () => {
        try {
            saved = Object.assign(saved, await json(`${o.api}/state`));
        } catch { /* show the defaults */ }
        choice.radioModel = saved.radioModel || '';
        choice.serialPort = saved.serialPort || '';
        choice.baudRate = Number(saved.baudRate) || suggestedBaud(choice.radioModel, { baudFor: o.baudFor, fallback: o.baudFallback });
        choice.bandPlan = saved.bandPlan || (o.bandPlans[0]?.value ?? '');
        if (typeof saved.swrStopEnabled === 'boolean') choice.swrStopEnabled = saved.swrStopEnabled;
        choice.swrStopLimit = cleanSwrLimit(saved.swrStopLimit) || SWR_STOP.suggested;
        if (extras.length) {
            try {
                const st = await json(`${o.api}/extras`);
                values = Object.assign({}, st.values || {});
                lists = st.lists || {};
            } catch { /* the fields start empty */ }
            const station = readStore(STATION_KEY, {}) || {};
            choice.callsign = cleanCallsign(station.call) || cleanCallsign(values.callsign) || '';
            choice.grid = cleanGrid(station.grid) || cleanGrid(readStore(HOME_KEY, '')) || '';
            for (const x of extras) {
                try { if (typeof x.isOn === 'function' && x.isOn(values)) ticked.add(x.id); } catch { /* not ticked */ }
            }
            refreshSteps();
        }
        render();
    })();
}
