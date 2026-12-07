// Which SDR streams this page receives: only the ones currently visible on screen
// (and none while the browser tab is hidden). Prefers the binary /ws/spectrum
// WebSocket when an onFrame callback is supplied, falling back to SignalR
// RadioHub.SubscribeSpectrum otherwise.

import { decodeBinaryFrame } from './spectrum-bins.js';

export const shown = el => !document.hidden && !!el && el.getClientRects().length > 0;

export function subscribeSpectrum(conn, wanted, onFrame) {
    if (typeof onFrame === 'function' && typeof WebSocket === 'function' && typeof location !== 'undefined' && location.host) {
        return subscribeBinary(wanted, onFrame);
    }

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
    };
}

function subscribeBinary(wanted, onFrame) {
    const proto = location.protocol === 'https:' ? 'wss:' : 'ws:';
    const url = `${proto}//${location.host}/ws/spectrum`;
    let ws = null;
    let closed = false;
    let sent = null;
    let reconnectTimer = null;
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
            scheduleReconnect();
            return;
        }
        ws.onopen = () => { sent = null; sendWanted(); };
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
            if (!closed) scheduleReconnect();
        };
        ws.onerror = () => { /* onclose handles reconnect */ };
    };

    const scheduleReconnect = () => {
        if (closed || reconnectTimer) return;
        reconnectTimer = setTimeout(() => { reconnectTimer = null; connect(); }, 1000);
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
        if (typeof document !== 'undefined') document.removeEventListener('visibilitychange', sendWanted);
        if (typeof window !== 'undefined') {
            window.removeEventListener('pagehide', onPageHide);
            window.removeEventListener('pageshow', onPageShow);
        }
        if (ws) { try { ws.close(); } catch {} ws = null; }
    };
}
