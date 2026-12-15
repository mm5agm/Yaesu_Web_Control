// Logger buttons: N1MM Logger+, DXLab, HRD Logbook, N3FJP ACL (Rick W2JAZ,
// 2026-12-10). Home has a button per logger (button[data-logger-app]), the
// Radio page a lamp key each; the Experimental view lists them in its Apps menu. Both call the same API:
//   POST /api/apps/{id}/launch   GET /api/apps/{id}/status
// A logger whose program YWC can't find offers Application Setup instead.
// The list of loggers lives in Models/LoggerApps.cs.

const POLL_MS = 5000;

/** Ids and names of the loggers on this page, from either view. */
function loggersOnPage() {
    const found = new Map();
    document.querySelectorAll("button[data-logger-app]").forEach((b) =>
        found.set(b.dataset.loggerApp, b.dataset.loggerName || b.dataset.loggerApp));
    const cfg = document.getElementById("appsLauncherConfig");
    if (cfg) {
        try {
            for (const a of JSON.parse(cfg.textContent || "[]")) {
                if (a && a.logger) found.set(String(a.id), String(a.label));
            }
        } catch { /* no menu */ }
    }
    return found;
}

function paint(id, name, { running, configured }) {
    const title = !configured && !running
        ? `${name} isn't set up yet: click to open Application Setup`
        : running ? `${name} is running` : `${name} is not running: click to open it`;

    const btn = document.querySelector(`button[data-logger-app="${id}"]`);
    const lamp = btn?.querySelector(".rp-lamp");
    if (lamp) {
        // Radio page: a lamp key, like CAT.
        lamp.className = "rp-lamp" + (running ? " on" : configured ? " bad" : "");
        btn.title = title;
    } else if (btn) {
        // Grey (not outline: Home's outline buttons are bigger) = not set up.
        btn.classList.remove("btn-secondary", "btn-success", "btn-danger");
        btn.classList.add(running ? "btn-success" : configured ? "btn-danger" : "btn-secondary");
        btn.title = title;
    }
    // Experimental view: the Apps menu item (helper published by _FlexScripts).
    window.setAppMenuItemStatus?.(id, { title, running });
}

const esc = (s) => String(s).replace(/[&<>"']/g, (c) =>
    ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[c]);

/**
 * A styled box instead of the browser's own confirm and alert boxes, which always say
 * "localhost:8080 says". Same dark look as the Memories confirm box. Resolves
 * true for the main button, false for the other one, Esc or a click outside.
 * buttons: [{ label, primary }]; the first primary button gets focus.
 */
function loggerDialog({ title, body, buttons }) {
    return new Promise((resolve) => {
        const dlg = document.createElement("dialog");
        dlg.className = "logger-dialog";
        dlg.setAttribute("aria-labelledby", "loggerDialogTitle");
        dlg.style.cssText = [
            "border-radius:10px", "border:2px solid #555", "background:#1e1e2e",
            "color:#e0e0e0", "padding:0", "max-width:440px", "width:90vw",
            "box-shadow:0 10px 40px rgba(0,0,0,0.7)", "font-family:inherit",
        ].join(";");
        const btnStyle = (primary) => primary
            ? "padding:6px 16px;border-radius:6px;border:1px solid #4a9;background:#2a5a3a;color:#dfe;cursor:pointer;font-size:0.9rem;font-weight:600"
            : "padding:6px 16px;border-radius:6px;border:1px solid #666;background:#2d2d44;color:#ccc;cursor:pointer;font-size:0.9rem";
        dlg.innerHTML =
            `<div style="padding:14px 20px;border-bottom:1px solid #3a3a4e;display:flex;align-items:center;gap:10px">` +
            `<span aria-hidden="true" style="font-size:1.3rem">&#128210;</span>` +
            `<h2 id="loggerDialogTitle" style="margin:0;font-size:1.05rem;font-weight:600;color:#fff">${esc(title)}</h2></div>` +
            `<div style="padding:16px 20px;font-size:0.92rem;line-height:1.5">${body}</div>` +
            `<div style="padding:12px 20px;border-top:1px solid #3a3a4e;display:flex;justify-content:flex-end;gap:8px">` +
            buttons.map((b, i) => `<button type="button" data-i="${i}" style="${btnStyle(b.primary)}">${esc(b.label)}</button>`).join("") +
            `</div>`;
        document.body.appendChild(dlg);
        const finish = (v) => { dlg.close(); dlg.remove(); resolve(v); };
        dlg.querySelectorAll("button[data-i]").forEach((b) =>
            b.addEventListener("click", () => finish(!!buttons[+b.dataset.i].primary)));
        dlg.addEventListener("cancel", (e) => { e.preventDefault(); finish(false); });
        dlg.addEventListener("click", (e) => { if (e.target === dlg) finish(false); });
        dlg.showModal();
        const first = buttons.findIndex((b) => b.primary);
        dlg.querySelector(`button[data-i="${first < 0 ? 0 : first}"]`)?.focus();
    });
}

async function offerSetup(name, data) {
    if (data && data.setup) {
        const go = await loggerDialog({
            title: `${name} isn't set up yet`,
            body: `<p style="margin:0 0 10px">YWC can't find the program that starts <b>${esc(name)}</b>.</p>` +
                `<p style="margin:0">Put its command line in <b>Application Setup</b>, under <b>Logger Buttons</b>. ` +
                `If ${esc(name)} isn't installed on this PC, untick <b>Show</b> there to hide this button.</p>`,
            buttons: [{ label: "Not now" }, { label: "Open Application Setup", primary: true }],
        });
        if (go) window.open(data.setup, "_blank", "noopener");
    } else {
        await loggerDialog({
            title: `Couldn't open ${name}`,
            body: `<p style="margin:0">${esc((data && data.error) || `${name} didn't start.`)}</p>`,
            buttons: [{ label: "OK", primary: true }],
        });
    }
}

export async function launchLoggerApp(id) {
    const name = loggersOnPage().get(id) || id;
    try {
        const r = await fetch(`/api/apps/${encodeURIComponent(id)}/launch`, { method: "POST" });
        const data = await r.json().catch(() => ({}));
        if (!r.ok) {
            offerSetup(name, data);
            return;
        }
        paint(id, name, { running: true, configured: true });
        if (data.alreadyRunning) {
            const btn = document.querySelector(`button[data-logger-app="${id}"]`);
            if (btn && !btn.querySelector(".rp-lamp")) {
                const text = btn.textContent;
                btn.textContent = `${name} already running`;
                setTimeout(() => { btn.textContent = text; }, 2000);
            }
            window.flashAppsNotice?.(`${name} already running`);
        }
    } catch (e) {
        offerSetup(name, { error: `Error opening ${name}: ${e.message}` });
    }
}

async function pollOnce() {
    for (const [id, name] of loggersOnPage()) {
        try {
            const r = await fetch(`/api/apps/${encodeURIComponent(id)}/status`);
            if (r.ok) paint(id, name, await r.json());
        } catch { /* YWC restarting: try again next time */ }
    }
}

window.launchLoggerApp = launchLoggerApp;

document.addEventListener("click", (e) => {
    const btn = e.target.closest?.("button[data-logger-app]");
    if (btn) launchLoggerApp(btn.dataset.loggerApp);
});

if (loggersOnPage().size > 0) {
    // The Experimental Apps menu is built after this module loads; a short
    // delay lets its items exist before the first paint.
    setTimeout(pollOnce, 1500);
    setInterval(pollOnce, POLL_MS);
}
