// Transmit keep-alive (review 2026-12-10 item 1).
//
// While this page holds transmit (it POSTed /api/cat/tx with transmit:true and
// the server said transmitting), it tells the server every 2 s that it is
// still here. If the page closes, crashes or loses the network, the keep-alives
// stop and the server turns transmit off 8 s later. The server also turns it off
// after 10 minutes and when the last browser connection closes.
//
// It watches fetch rather than each TX button, so every caller (main page,
// Flex UI, Remote Audio pop-out, Meter Calibration, the TX shortcut key) is
// covered without changes. Loaded once per page, before the scripts that key.
(function () {
    'use strict';
    if (window.__txKeepAlive || typeof window.fetch !== 'function') return;

    const TX_PATH = '/api/cat/tx';
    const KEEPALIVE_PATH = '/api/cat/tx/keepalive';
    const EVERY_MS = 2000;
    const originalFetch = window.fetch.bind(window);
    let timer = null;

    function stop() {
        if (timer !== null) clearInterval(timer);
        timer = null;
    }

    async function ping() {
        try {
            const r = await originalFetch(KEEPALIVE_PATH, { method: 'POST', cache: 'no-store' });
            if (!r.ok) return;
            const d = await r.json();
            if (d && d.held === false) stop();   // turned off elsewhere, or by the watchdog
        } catch { /* a missed ping is fine; four in a row is the point */ }
    }

    function start() {
        if (timer !== null) return;
        timer = setInterval(ping, EVERY_MS);
    }

    function txPost(input, init) {
        try {
            const url = new URL(typeof input === 'string' ? input : (input && input.url) || '', location.href);
            if (url.origin !== location.origin || url.pathname !== TX_PATH) return false;
            const method = (init && init.method) || (input && input.method) || 'GET';
            return method.toUpperCase() === 'POST';
        } catch { return false; }
    }

    window.fetch = async function (input, init) {
        const response = await originalFetch(input, init);
        if (txPost(input, init) && response.ok) {
            response.clone().json().then(d => {
                if (d && d.transmitting === true) start();
                else stop();
            }).catch(() => { });
        }
        return response;
    };

    window.__txKeepAlive = { stop, get running() { return timer !== null; } };
})();
