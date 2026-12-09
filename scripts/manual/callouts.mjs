// Makes the manual's numbered-callout screenshots from the running app.
//
// For each shot in callouts.json it opens the page in headless Chrome, finds
// each numbered control by its CSS selector, puts a numbered badge beside it,
// and saves the picture to pictures/<file>. The badges are added to the page
// only for the picture; nothing on the page is clicked or changed, so it is
// safe with the radio connected.
//
// The numbered list that explains each badge is written by hand in the manual
// page. Keep the numbers in callouts.json and the list in step.
//
// Usage:
//   1. Start YWC (it must be on http://localhost:8080/ with the radio connected).
//   2. node scripts/manual/callouts.mjs            (every shot)
//      node scripts/manual/callouts.mjs radio      (only shots whose name has "radio")
//      node scripts/manual/callouts.mjs --list     (print each shot's numbers and selectors)
//      node scripts/manual/callouts.mjs radio --ids (list the page's ids and positions, to pick selectors)
//
// Needs Chrome or Edge. Node 24's global WebSocket means no npm packages.

import { spawn } from 'node:child_process';
import { existsSync, mkdtempSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const here = dirname(fileURLToPath(import.meta.url));
const repo = join(here, '..', '..');
const spec = JSON.parse(readFileSync(join(here, 'callouts.json'), 'utf8'));
const base = process.env.YWC_URL || spec.baseUrl || 'http://localhost:8080';
const PORT = 9334;
const sleep = ms => new Promise(r => setTimeout(r, ms));

const args = process.argv.slice(2);
if (args.includes('--list')) {
    for (const s of spec.shots) {
        console.log(`${s.name}  ->  pictures/${s.file}`);
        s.callouts.forEach((c, i) => console.log(`  ${i + 1}. ${c.label}   [${c.selector}]`));
    }
    process.exit(0);
}
const filter = args.find(a => !a.startsWith('--'));
const shots = spec.shots.filter(s => !filter || s.name.includes(filter));
if (!shots.length) { console.error(`No shot matches "${filter}".`); process.exit(1); }

const chrome = [
    process.env.CHROME,
    'C:/Program Files/Google/Chrome/Application/chrome.exe',
    'C:/Program Files (x86)/Microsoft/Edge/Application/msedge.exe',
    '/Applications/Google Chrome.app/Contents/MacOS/Google Chrome',
    '/usr/bin/google-chrome', '/usr/bin/chromium',
].find(p => p && existsSync(p));
if (!chrome) { console.error('Chrome or Edge not found; set CHROME to its path.'); process.exit(1); }

const profile = mkdtempSync(join(tmpdir(), 'ywc-callouts-'));
const proc = spawn(chrome, [
    '--headless=new', `--remote-debugging-port=${PORT}`, `--user-data-dir=${profile}`,
    '--hide-scrollbars', '--mute-audio', '--no-first-run', 'about:blank',
], { stdio: 'ignore' });

let ws, id = 0;
const pending = new Map();
const send = (method, params = {}) => new Promise((res, rej) => {
    const n = ++id;
    pending.set(n, m => m.error ? rej(new Error(`${method}: ${m.error.message}`)) : res(m.result));
    ws.send(JSON.stringify({ id: n, method, params }));
});
const evaluate = async expr => {
    const r = await send('Runtime.evaluate', { expression: expr, awaitPromise: true, returnByValue: true });
    if (r.exceptionDetails) throw new Error(r.exceptionDetails.exception?.description || r.exceptionDetails.text);
    return r.result.value;
};

// Runs in the page: puts a badge beside each target and reports any it can't find.
function addBadges(callouts, style) {
    const s = document.createElement('style');
    s.textContent = `.ywc-callout{position:absolute;z-index:2147483647;width:${style.size}px;height:${style.size}px;
        border-radius:50%;background:${style.fill};color:#fff;font:bold ${Math.round(style.size * 0.55)}px/${style.size}px Arial,sans-serif;
        text-align:center;box-shadow:0 0 0 2px #fff,0 2px 6px rgba(0,0,0,.6);pointer-events:none}
        .ywc-callout-ring{position:absolute;z-index:2147483646;border:2px solid ${style.fill};border-radius:6px;pointer-events:none;
        box-shadow:0 0 0 1px rgba(255,255,255,.7)}`;
    document.head.appendChild(s);
    const missing = [];
    callouts.forEach((c, i) => {
        // index: which match to use when several share the selector (0 = first).
        // all: one ring round every visible match, such as a pair of boxes.
        const rects = [...document.querySelectorAll(c.selector)].map(e => e.getBoundingClientRect())
            .filter(q => q.width > 0 && q.height > 0);
        const picked = c.all ? rects : rects.slice(c.index || 0, (c.index || 0) + 1);
        if (!picked.length) { missing.push(`${i + 1}. ${c.selector}`); return; }
        // grow: [left, top, right, bottom] pixels added to the box, to take in a label beside the control.
        const [gl, gt, gr, gb] = c.grow || [0, 0, 0, 0];
        const left = Math.min(...picked.map(q => q.left)) - gl, top = Math.min(...picked.map(q => q.top)) - gt;
        const r = { left, top, width: Math.max(...picked.map(q => q.right)) + gr - left, height: Math.max(...picked.map(q => q.bottom)) + gb - top };
        const x0 = r.left + scrollX, y0 = r.top + scrollY, d = style.size;
        if (c.ring !== false) {
            const ring = document.createElement('div');
            ring.className = 'ywc-callout-ring';
            Object.assign(ring.style, { left: `${x0 - 3}px`, top: `${y0 - 3}px`, width: `${r.width + 2}px`, height: `${r.height + 2}px` });
            document.body.appendChild(ring);
        }
        // Badge on the chosen corner of the control, half outside it.
        const at = c.at || 'tl';
        const x = at.includes('r') ? x0 + r.width - d / 2 : at.includes('c') ? x0 + r.width / 2 - d / 2 : x0 - d / 2;
        const y = at.includes('b') ? y0 + r.height - d / 2 : at.includes('m') ? y0 + r.height / 2 - d / 2 : y0 - d / 2;
        const b = document.createElement('div');
        b.className = 'ywc-callout';
        b.textContent = String(i + 1);
        Object.assign(b.style, {
            left: `${Math.max(2, x + (c.dx || 0))}px`,
            top: `${Math.max(2, y + (c.dy || 0))}px`,
        });
        document.body.appendChild(b);
    });
    return missing;
}

let failed = false;
try {
    let target;
    for (let i = 0; i < 60 && !target; i++) {
        try {
            const list = await (await fetch(`http://127.0.0.1:${PORT}/json/list`)).json();
            target = list.find(t => t.type === 'page' && t.webSocketDebuggerUrl);
        } catch { /* not up yet */ }
        if (!target) await sleep(250);
    }
    if (!target) throw new Error('Chrome did not start');
    ws = new WebSocket(target.webSocketDebuggerUrl);
    await new Promise((r, j) => { ws.addEventListener('open', r, { once: true }); ws.addEventListener('error', j, { once: true }); });
    ws.addEventListener('message', ev => {
        const m = JSON.parse(ev.data);
        if (m.id && pending.has(m.id)) { pending.get(m.id)(m); pending.delete(m.id); }
    });
    await send('Page.enable');
    // "fakeCalls": true in callouts.json turns every call drawn on a canvas or shown
    // as page text into a made-up one (fakeCall, default AA9ZZZ); calls in keepCalls
    // (the author's own) stay. Off by default: public spot labels may stay real, but
    // use it for a page showing a log, names or a QSO decode.
    const fake = spec.fakeCall ?? 'AA9ZZZ', keep = spec.keepCalls ?? ['MM5AGM'];
    const callRe = '(?<![A-Z0-9/])(?:[A-Z]{1,2}|[0-9][A-Z]|[A-Z][0-9])[0-9][A-Z]{1,4}(?:/[A-Z0-9]+)?(?![A-Z0-9])';
    const fakeCalls = `(() => {
        const re = new RegExp(${JSON.stringify(callRe)}, 'g'), keep = new Set(${JSON.stringify(keep)});
        window.__ywcFakeCalls = t => typeof t === 'string' ? t.replace(re, c => keep.has(c.split('/')[0]) ? c : ${JSON.stringify(fake)}) : t;
        for (const k of ['fillText', 'strokeText']) {
            const orig = CanvasRenderingContext2D.prototype[k];
            CanvasRenderingContext2D.prototype[k] = function (t, ...rest) { return orig.call(this, window.__ywcFakeCalls(t), ...rest); };
        }
    })()`;
    if (spec.fakeCalls) await send('Page.addScriptToEvaluateOnNewDocument', { source: fakeCalls });

    for (const shot of shots) {
        const w = shot.width || 1600, h = shot.height || 1000;
        await send('Emulation.setDeviceMetricsOverride', { width: w, height: h, deviceScaleFactor: shot.scale || 1, mobile: false });
        await send('Page.navigate', { url: base + shot.path });
        await sleep(shot.wait ?? 6000);   // let the page connect and fill in live values
        if (shot.waitFor) {
            for (let i = 0; i < 40 && !(await evaluate(`!!document.querySelector(${JSON.stringify(shot.waitFor)})`)); i++) await sleep(250);
        }
        if (args.includes('--ids')) {
            // Helps pick selectors: every visible element with an id, and where it is.
            const rows = await evaluate(`[...document.querySelectorAll('[id]')].map(e => {
                const r = e.getBoundingClientRect();
                return r.width >= 12 && r.height >= 8 && r.bottom > 0 && r.right > 0
                    ? '#' + e.id + '  ' + Math.round(r.left) + ',' + Math.round(r.top) + '  ' + Math.round(r.width) + 'x' + Math.round(r.height)
                      + '  ' + (e.innerText || '').trim().replace(/\\s+/g, ' ').slice(0, 30) : null;
            }).filter(Boolean).concat((() => {
                // Pages built by script often have few ids: list each class too, with
                // how many elements carry it and where the first visible one is.
                const seen = new Map();
                for (const e of document.querySelectorAll('[class]')) {
                    const r = e.getBoundingClientRect();
                    if (r.width < 12 || r.height < 8 || r.bottom < 0 || r.right < 0) continue;
                    for (const c of e.classList) {
                        const s = seen.get(c);
                        if (s) { s.n++; continue; }
                        seen.set(c, { n: 1, row: Math.round(r.left) + ',' + Math.round(r.top) + '  ' + Math.round(r.width) + 'x' + Math.round(r.height)
                            + '  ' + (e.innerText || '').trim().replace(/\\s+/g, ' ').slice(0, 30) });
                    }
                }
                return [...seen].map(([c, s]) => '.' + c + ' (' + s.n + ')  ' + s.row);
            })())`);
            console.log(`--- ${shot.name} (${base + shot.path})\n${rows.join('\n')}`);
            continue;
        }
        if (spec.fakeCalls) await evaluate(`(() => {
            const w = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
            for (let n; (n = w.nextNode());) { const t = window.__ywcFakeCalls(n.nodeValue); if (t !== n.nodeValue) n.nodeValue = t; }
        })()`);
        // css: extra styles for this picture only, such as wider gaps so a badge
        // beside one group doesn't cover the next. The page itself is unchanged.
        if (shot.css) await evaluate(`(() => { const s = document.createElement('style'); s.textContent = ${JSON.stringify(shot.css)}; document.head.appendChild(s); })()`);
        if (shot.css) await sleep(200);
        const missing = await evaluate(`(${addBadges})(${JSON.stringify(shot.callouts)}, ${JSON.stringify({ size: 26, fill: '#e8590c', ...spec.style })})`);
        await sleep(200);
        // clip: { from, to } takes the full width from the top of one element to
        // the bottom of another, so one tall page can make several pictures.
        const clip = shot.clip
            ? await evaluate(`(() => {
                const a = document.querySelector(${JSON.stringify(shot.clip.from)}), b = document.querySelector(${JSON.stringify(shot.clip.to)});
                if (!a || !b) return null;
                const pad = ${shot.clip.pad ?? 16};
                const y0 = Math.max(0, a.getBoundingClientRect().top + scrollY - pad), y1 = b.getBoundingClientRect().bottom + scrollY + pad;
                return { x: 0, y: y0, width: document.documentElement.scrollWidth, height: y1 - y0, scale: 1 };
            })()`)
            : shot.fullPage
                ? await evaluate(`({x:0,y:0,width:document.documentElement.scrollWidth,height:document.documentElement.scrollHeight,scale:1})`)
                : undefined;
        if (shot.clip && !clip) throw new Error(`${shot.name}: clip element not found`);
        const { data } = await send('Page.captureScreenshot', { format: 'png', captureBeyondViewport: !!(shot.fullPage || shot.clip), ...(clip && { clip }) });
        writeFileSync(join(repo, 'pictures', shot.file), Buffer.from(data, 'base64'));
        console.log(`${shot.name}: pictures/${shot.file} (${shot.callouts.length - missing.length}/${shot.callouts.length} callouts)`);
        if (missing.length) { failed = true; console.log(`  not found: ${missing.join(', ')}`); }
    }
} catch (e) {
    failed = true;
    console.error(e.message);
} finally {
    ws?.close();
    proc.kill();
    await sleep(500);
    try { rmSync(profile, { recursive: true, force: true }); } catch { /* Chrome may still hold it briefly */ }
}
process.exit(failed ? 1 : 0);
