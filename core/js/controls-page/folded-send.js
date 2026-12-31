// folded-send.js - sends a setting that is changing quickly. While one write is
// on its way the newer values wait, and only the last of them is sent, so a
// slider dragged across the screen doesn't queue up writes to the radio.

/** Returns send(key, value, write): write(value) resolves when the radio has it. */
export function foldedSend() {
    const queue = {};
    return async function send(key, value, write) {
        const q = queue[key] ??= { busy: false };
        q.next = { value, write };
        if (q.busy) return;
        q.busy = true;
        try {
            while (q.next) {
                const { value: v, write: w } = q.next;
                q.next = null;
                await w(v);
            }
        } finally { q.busy = false; }
    };
}
