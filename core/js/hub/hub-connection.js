// Radio Web Control - hub connection
// Shared by Icom Web Control and Yaesu Web Control. This file is copied into
// each app's wwwroot at build time - see js/README.md. Edit it here, in the
// core, never in a wwwroot copy.
//
// Builds every /radioHub connection the same way. Loaded as a plain script
// straight after signalr.min.js, so it is available to classic scripts
// (site.js) and to modules alike - modules are deferred, so they run after
// this. Served at /js/hub/hub-connection.js.
//
// The server half lives in each app's Program.cs: ClientTimeoutInterval must
// be longer than SERVER_TIMEOUT_MS below, and KeepAliveInterval well under it.
//
// Why this exists, measured in Yaesu Web Control on 2026-09-19:
//
//   12:49:16  Shutdown countdown cancelled (browser connected)   <- an About page
//             ... 24 minutes, tab open and visible on screen ...
//   13:13:40  Last live browser connection dropped
//   13:14:10  No clients reconnected -- stopping application
//
// The About page was never touched and never closed. Its connection went
// quiet, the server stopped counting it, and 30 seconds later the host exited
// underneath a page that still looked fine. Clicking a link then gave
// ERR_CONNECTION_REFUSED.
//
// Two separate defaults conspired:
//
//   * The server dropped a client that had sent nothing for 30 seconds
//     (HubOptions.ClientTimeoutInterval). Everything that keeps a browser
//     "alive" -- SignalR's own ping and our 5-second Heartbeat -- is a JS
//     timer, and a browser is free to throttle or freeze timers in a tab it
//     considers background. The apps' Program.cs allows two minutes, which is
//     longer than any throttling a browser applies.
//
//   * withAutomaticReconnect() with no argument retries at 0s, 2s, 10s and
//     30s and then gives up for good. So the drop was permanent: even had the
//     host still been running, that page would never have come back.
//
// Both ends are fixed here and in Program.cs. Closing a tab still shuts the
// host down promptly -- that path is a clean socket close, which the server
// sees at once, and is not affected by the timeout above.

(function () {
    "use strict";

    // Retry forever. The point is not speed of recovery but that there is no
    // attempt count after which the page is dead; a laptop shut for an hour
    // should still find its way back.
    var RETRY_DELAYS_MS = [0, 2000, 5000, 10000];
    var RETRY_CAP_MS = 15000;

    // Must stay below the server's ClientTimeoutInterval (2 minutes) or the
    // client will declare the server gone while the server is happy.
    var SERVER_TIMEOUT_MS = 100000;
    var KEEPALIVE_MS = 15000;

    var retryPolicy = {
        nextRetryDelayInMilliseconds: function (ctx) {
            var i = ctx.previousRetryCount;
            return i < RETRY_DELAYS_MS.length ? RETRY_DELAYS_MS[i] : RETRY_CAP_MS;
        }
    };

    // ---- The app has closed ------------------------------------------------
    //
    // The server sends ServerShutdown just before it stops. It is handled here,
    // on every connection, so that no page of either app can be left looking
    // live with nothing behind it.

    var connections = [];
    var stopped = false;

    function appName() {
        var app = document.documentElement.getAttribute("data-app");
        return app === "iwc" ? "Icom Web Control" : app === "ywc" ? "Yaesu Web Control" : "The app";
    }

    function onThisPc() {
        var h = location.hostname;
        return h === "localhost" || h === "127.0.0.1" || h === "[::1]";
    }

    function showStopped(restarting) {
        var name = appName();
        // A modal dialog sits above everything, pop-ups included, and keeps the
        // keyboard and a screen reader out of the dead page behind it. Opaque,
        // so panels that animate themselves don't show through.
        var box = document.createElement("dialog");
        box.id = "rwcServerStopped";
        box.setAttribute("role", "alertdialog");
        box.setAttribute("aria-labelledby", "rwcServerStoppedTitle");
        box.setAttribute("aria-describedby", "rwcServerStoppedText");
        box.style.cssText = "position:fixed;inset:0;width:100vw;height:100vh;max-width:none;max-height:none;" +
            "margin:0;border:0;box-sizing:border-box;padding:24px;z-index:99999;background:#141820;color:#e0e0e0;" +
            "display:flex;flex-direction:column;justify-content:center;align-items:center;text-align:center;" +
            "font-family:system-ui,sans-serif";

        var title = document.createElement("div");
        title.id = "rwcServerStoppedTitle";
        title.style.cssText = "font-size:2rem;margin-bottom:0.5rem";
        title.textContent = name + (restarting ? " is restarting" : " has closed");

        var text = document.createElement("div");
        text.id = "rwcServerStoppedText";
        text.style.cssText = "font-size:1rem;max-width:520px;line-height:1.5;margin-bottom:1.5rem;color:#aab";
        text.textContent = restarting
            ? "This page comes back by itself when it is ready. If it doesn't, press Reload page."
            : "This page no longer controls the radio. You can close it. If you start " + name +
              " again, press Reload page to carry on here.";

        var reload = document.createElement("button");
        reload.type = "button";
        reload.id = "rwcServerStoppedReload";
        reload.style.cssText = "padding:8px 22px;border-radius:6px;border:1px solid #4a8abf;background:#2a4860;" +
            "color:#e0e0ff;cursor:pointer;font-size:0.95rem";
        reload.textContent = "Reload page";
        reload.addEventListener("click", function () { location.reload(); });

        box.appendChild(title);
        box.appendChild(text);
        box.appendChild(reload);
        box.addEventListener("cancel", function (e) { e.preventDefault(); });
        document.body.appendChild(box);
        // Without showModal the fixed box still covers the page.
        try { box.showModal(); } catch (e) { box.setAttribute("open", ""); }
    }

    // Reload once the restarted app answers. The old one can still answer for a
    // few seconds while it stops, so wait for a miss, or long enough to be sure.
    function reloadWhenBack() {
        var began = Date.now(), missed = false;
        setInterval(function () {
            fetch(location.href, { method: "HEAD", cache: "no-store" }).then(function () {
                if (missed || Date.now() - began > 20000) location.reload();
            }, function () { missed = true; });
        }, 1000);
    }

    function serverStopped(update) {
        if (stopped) return;
        stopped = true;
        try { showStopped(!!update.restart); } catch (e) { /* still stop the connections */ }
        // Closing our end leaves the server nothing to wait for as it stops.
        connections.forEach(function (c) {
            try { Promise.resolve(c.stop()).catch(function () { }); } catch (e) { /* already closed */ }
        });
        if (update.restart) reloadWhenBack();
        // Another copy is taking over on this PC and opens its own page, so this
        // one should go. A browser refuses if the user has moved between pages
        // in this tab; then the notice stays.
        else if (update.closePage && onThisPc()) window.close();
    }

    // ---- The RTTY tuner is holding the mode --------------------------------
    //
    // While the tuner is open it puts the radio back in RTTY whenever the mode
    // is changed. Only the tuner's own window said so, and it can be on another
    // screen, so to anyone pressing a mode key the key looked broken. Said here,
    // beside the mode control, on every page that has one.

    var MODE_CONTROLS = "#modeSelectA, #modeButtonA, .rp-modes, .rc-mode, [data-mode-keys]";
    var HELD_MS = 12000;
    var heldBox = null, heldTimer = 0;

    function modeControl() {
        var all = document.querySelectorAll(MODE_CONTROLS);
        for (var i = 0; i < all.length; i++) {
            var at = all[i].getBoundingClientRect();
            if (at.width && at.height) return at;
        }
        return null;
    }

    function modeHeld(mode) {
        var at = modeControl();
        if (!at || !mode) return;
        if (!heldBox) {
            heldBox = document.createElement("div");
            heldBox.id = "rwcModeHeld";
            heldBox.setAttribute("role", "status");
            document.body.appendChild(heldBox);
        }
        heldBox.textContent = "The RTTY tuner is open, so the mode stays in " + mode +
            ". Close the tuner to change mode.";
        // Clicks go through it, so it can't be in the way of a key. Above the
        // mode control when there is no room below.
        var below = at.bottom + 70 < window.innerHeight;
        heldBox.style.cssText = "position:fixed;z-index:99998;max-width:min(420px,calc(100vw - 16px));box-sizing:border-box;" +
            "padding:8px 14px;border-radius:8px;background:#ffc107;color:#000;font:600 15px/1.35 system-ui,sans-serif;" +
            "box-shadow:0 4px 18px rgba(0,0,0,.6);pointer-events:none;" +
            "left:" + Math.max(8, Math.min(at.left, window.innerWidth - 428)) + "px;" +
            (below ? "top:" + (at.bottom + 6) + "px" : "bottom:" + (window.innerHeight - at.top + 6) + "px");
        clearTimeout(heldTimer);
        heldTimer = setTimeout(function () { heldBox.remove(); heldBox = null; }, HELD_MS);
    }

    /**
     * Build a hub connection that will not quietly give up.
     *
     * @param {string} url hub path, e.g. "/radioHub"
     * @returns {object} an unstarted HubConnection
     */
    window.rwcHubConnection = function (url) {
        var conn = new signalR.HubConnectionBuilder()
            .withUrl(url)
            .withAutomaticReconnect(retryPolicy)
            .build();

        conn.serverTimeoutInMilliseconds = SERVER_TIMEOUT_MS;
        conn.keepAliveIntervalInMilliseconds = KEEPALIVE_MS;

        connections.push(conn);
        conn.on("RadioStateUpdate", function (update) {
            if (update && update.property === "ServerShutdown") serverStopped(update);
            if (update && update.property === "ModeHeld") modeHeld(update.value);
            // A Quick settings switch changed here or in another window (ui/quick-settings.js).
            if (update && update.property === "QuickSetting")
                window.dispatchEvent(new CustomEvent("rwc-quick-setting", { detail: update.value }));
        });

        // A frozen tab cannot run the reconnect timer either, so coming back
        // to the tab is itself a reason to try. Cheap, and it is the moment
        // the user is most likely to be about to click something.
        document.addEventListener("visibilitychange", function () {
            if (stopped || document.visibilityState !== "visible") return;
            if (conn.state !== signalR.HubConnectionState.Disconnected) return;
            conn.start().catch(function () { /* the retry policy has it */ });
        });

        return conn;
    };
})();
