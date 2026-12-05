// Radio Web Control - first-run setup wizard page
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.
//
// One question at a time: radio, port, baud rate, a connection test, band
// plan. The radio choices are saved when the test step is left (or the test
// is run), the band plan when its step is left. Nothing here transmits: the
// test is the app's own Test Connection, which only reads the radio's ID.

import { STEPS, STEP_TITLES, nextStep, canAdvance, orderPorts, suggestedPort, suggestedBaud, labelOf } from './setup-wizard-data.js';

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
`;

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
 * options.api          the app's wizard API: GET state, POST radio, POST band-plan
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
 * options.doneHref     where Finish goes
 *
 * POST radio answers { saved, changed, restartNeeded, notReady? }: notReady is
 * shown as the test result, without testing, when the app won't open the port yet.
 */
export function startSetupWizard(root, options = {}) {
    const o = Object.assign({
        api: '/api/setup-wizard', portsApi: '/api/ports', testApi: '', appName: '',
        models: [], bauds: [], bandPlans: [], baudFor: {}, baudFallback: 0,
        baudNote: () => '', portHelp: '', catRole: '', standardRole: '', findRadio: null, doneHref: '/',
    }, options);
    document.head.append(el('style', { text: CSS }));

    const choice = { radioModel: '', serialPort: '', baudRate: 0, bandPlan: '' };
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
        } catch (e) {
            if (err) err.textContent = e.message;
            return;
        }
        step = nextStep(step, dir);
        if (step === 'port') await loadPorts();
        render();
        wrap.querySelector('input:checked, input, select, button.primary')?.focus();
    }

    function body() {
        switch (step) {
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
            case 'done':
                return [
                    el('p', { text: `${o.appName} is set up.` }),
                    el('dl', {},
                        el('dt', { text: 'Radio' }), el('dd', { text: labelOf(o.models, choice.radioModel) }),
                        el('dt', { text: 'Port' }), el('dd', { text: `${choice.serialPort} at ${choice.baudRate}` }),
                        el('dt', { text: 'Band plan' }), el('dd', { text: labelOf(o.bandPlans, choice.bandPlan) })),
                    restartNeeded ? el('p', { class: 'hint', text: `You changed the radio model: close ${o.appName} from its tray icon and start it again so every page uses the new radio.` }) : null,
                    el('p', { class: 'help', text: 'Everything else, such as audio, the DX cluster and the band scope, is in Settings.' }),
                ];
        }
        return [];
    }

    function render() {
        const i = STEPS.indexOf(step);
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
            el('div', { class: 'steps', text: step === 'done' ? 'Done' : `Step ${i + 1} of ${STEPS.length - 1}` }),
            el('div', { class: 'card' }, el('h2', { text: STEP_TITLES[step] }), ...body()),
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
        render();
    })();
}
