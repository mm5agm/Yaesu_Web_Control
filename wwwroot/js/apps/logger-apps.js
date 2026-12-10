// Logger buttons: N1MM Logger+, DXLab, HRD Logbook, N3FJP ACL (Rick W2JAZ,
// 2026-12-10). Home has a button per logger (button[data-logger-app]); the
// Experimental view lists them in its Apps menu. Both call the same API:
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
    if (btn) {
        // Grey (not outline: Home's outline buttons are bigger) = not set up.
        btn.classList.remove("btn-secondary", "btn-success", "btn-danger");
        btn.classList.add(running ? "btn-success" : configured ? "btn-danger" : "btn-secondary");
        btn.title = title;
    }
    // Experimental view: the Apps menu item (helper published by _FlexScripts).
    window.setAppMenuItemStatus?.(id, { title, running });
}

function offerSetup(name, data) {
    const msg = (data && data.error) || `${name} isn't set up yet.`;
    if (data && data.setup && confirm(`${msg}\n\nOpen Application Setup in a new tab now?`)) {
        window.open(data.setup, "_blank", "noopener");
    } else if (!(data && data.setup)) {
        alert(msg);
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
            if (btn) {
                const text = btn.textContent;
                btn.textContent = `${name} already running`;
                setTimeout(() => { btn.textContent = text; }, 2000);
            }
            window.flashAppsNotice?.(`${name} already running`);
        }
    } catch (e) {
        alert(`Error opening ${name}: ${e.message}`);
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
