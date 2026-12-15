// Which SDR streams this page receives: only the ones currently visible on screen
// (and none while the browser tab is hidden). Prefers the binary /ws/spectrum
// WebSocket when an onFrame callback is supplied. SignalR RadioHub.SubscribeSpectrum
// is used otherwise, and also when /ws/spectrum cannot be opened (a proxy that drops
// WebSocket upgrades, a refused origin, too many clients) - until it connects.

import { decodeBinaryFrame } from './spectrum-bins.js';

export const shown = el => !document.hidden && !!el && el.getClientRects().length > 0;

export function subscribeSpectrum(conn, wanted, onFrame) {
    if (typeof onFrame === 'function' && typeof WebSocket === 'function' && typeof location !== 'undefined' && location.host) {
        return subscribeBinary(wanted, onFrame, conn ? () => subscribeSignalR(conn, wanted) : null);
    }
    return subscribeSignalR(conn, wanted);
}

function subscribeSignalR(conn, wanted) {
    let sent = null;
    const sync = () => {
        if (conn.state !== 'Connected') { sent = null; return; }
        const ids = wanted();
        const key = conn.connectionId + ':' + ids.join();
        if (key === sent) return;
        sent = key;
        conn.invoke('SubscribeSpectrum', ids).catch(() => { sent = null; });
    };
    const timer = setInterval(sync, 250);
    if (typeof document !== 'undefined') document.addEventListener('visibilitychange', sync);
    return () => {
        clearInterval(timer);
        if (typeof document !== 'undefined') document.removeEventListener('visibilitychange', sync);
        if (conn.state === 'Connected') conn.invoke('SubscribeSpectrum', []).catch(() => {});
    };
}

// Connections that never opened, in a row, before the SignalR fallback starts.
const FALLBACK_AFTER_FAILURES = 3;
const MAX_RETRY_MS = 30000;

function subscribeBinary(wanted, onFrame, startFallback) {
    const proto = location.protocol === 'https:' ? 'wss:' : 'ws:';
    const url = `${proto}//${location.host}/ws/spectrum`;
    let ws = null;
    let closed = false;
    let sent = null;
    let reconnectTimer = null;
    let failures = 0;       // consecutive connections that never opened

    let stopFallback = null;
    const scratch = { A: null, B: null };

    const sendWanted = () => {
        if (!ws || ws.readyState !== WebSocket.OPEN) { sent = null; return; }
        const mask = wanted().join('');
        if (mask === sent) return;
        sent = mask;
        try { ws.send(mask); } catch { sent = null; }
    };

    const connect = () => {
        if (closed) return;
        try {
            ws = new WebSocket(url);
            ws.binaryType = 'arraybuffer';
        } catch {
            failures++;
            scheduleReconnect();
            return;
        }
        let didOpen = false;
        ws.onopen = () => {
            didOpen = true;
            failures = 0;
            if (stopFallback) { stopFallback(); stopFallback = null; }
            sent = null;
            sendWanted();
        };
        ws.onmessage = ev => {
            if (!(ev.data instanceof ArrayBuffer)) return;
            const id = ev.data.byteLength > 0 ? String.fromCharCode(new Uint8Array(ev.data, 0, 1)[0]) : '';
            const frame = decodeBinaryFrame(ev.data, scratch[id]);
            if (!frame) return;
            scratch[frame.sdrId] = frame.bins;
            onFrame(frame);
        };
        ws.onclose = () => {
            ws = null;
            sent = null;
            if (!didOpen) failures++;
            if (!didOpen && failures >= FALLBACK_AFTER_FAILURES && startFallback && !stopFallback && !closed)
                stopFallback = startFallback();
            if (!closed) scheduleReconnect();
        };
        ws.onerror = () => { /* onclose handles reconnect */ };
    };

    const scheduleReconnect = () => {
        if (closed || reconnectTimer) return;
        // 1 s after a dropped connection; 1, 2, 4 ... 30 s while it keeps failing to open.
        const delay = Math.min(MAX_RETRY_MS, 1000 * 2 ** Math.max(0, failures - 1));
        reconnectTimer = setTimeout(() => { reconnectTimer = null; connect(); }, delay);
    };

    const onPageHide = () => {
        if (reconnectTimer) { clearTimeout(reconnectTimer); reconnectTimer = null; }
        sent = null;
        if (ws) { try { ws.close(); } catch {} ws = null; }
    };
    const onPageShow = () => {
        if (!closed && !ws) connect();
        else sendWanted();
    };

    connect();
    const poll = setInterval(sendWanted, 250);
    if (typeof document !== 'undefined') document.addEventListener('visibilitychange', sendWanted);
    if (typeof window !== 'undefined') {
        window.addEventListener('pagehide', onPageHide);
        window.addEventListener('pageshow', onPageShow);
    }

    return () => {
        closed = true;
        clearInterval(poll);
        if (reconnectTimer) clearTimeout(reconnectTimer);
        if (stopFallback) { stopFallback(); stopFallback = null; }
        if (typeof document !== 'undefined') document.removeEventListener('visibilitychange', sendWanted);
        if (typeof window !== 'undefined') {
            window.removeEventListener('pagehide', onPageHide);
            window.removeEventListener('pageshow', onPageShow);
        }
        if (ws) { try { ws.close(); } catch {} ws = null; }
    };
}
