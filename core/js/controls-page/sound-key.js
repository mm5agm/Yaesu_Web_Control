// sound-key.js - the Listen key of the Controls page: the radio's sound through the
// tablet, with the shared Remote Audio (core/js/audio). It only ever listens: it
// never asks for the microphone, and tells the server so.
//
// The browser's audio output is made at the moment of the tap. Made later, after
// the connection is up, an iPhone or iPad keeps it silent.

import { createAudioSession } from '../audio/audio-session.js?v=1';

const NOT_SECURE = 'Browsers only play the radio on a secure (https) page. On the computer, turn on HTTPS in Settings. Then open this page at its https address.';
const SWITCHED_OFF = 'Remote Audio is off. On the computer, turn it on in Settings.';
const LOST = 'The sound stopped: the connection was lost. Press Listen to start it again.';

const newOutput = () => {
    // Play even with an iPhone's silent switch on, as a music player does.
    try { if (navigator.audioSession) navigator.audioSession.type = 'playback'; } catch { /* not in this browser */ }
    const out = new AudioContext({ sampleRate: 48000, latencyHint: 'interactive' });
    out.resume().catch(() => { });
    return out;
};
const remoteAudioOn = async () => {
    const res = await fetch('/api/audio/status', { cache: 'no-store' });
    if (!res.ok) throw new Error('The computer did not answer. Try again.');
    return (await res.json()).enabled === true;
};

/**
 * @param {object} o
 * @param {(state:'off'|'starting'|'on', problem:string) => void} o.show
 * @param {{maxFrames,prefillFrames}} [o.jitter]   the app's starting buffer
 * The rest are for the tests: isOn, output, session, secure.
 */
export function soundKey({ show, jitter, isOn = remoteAudioOn, output = newOutput, session = createAudioSession, secure = () => window.isSecureContext }) {
    let mine = null;      // { session, out } while starting or on

    function end(problem = '') {
        const old = mine;
        mine = null;
        show('off', problem);
        if (!old) return;
        Promise.resolve(old.session?.stop()).catch(() => { }).then(() => {
            if (old.out.state !== 'closed') return old.out.close();
        }).catch(() => { });
    }

    async function begin() {
        if (!secure()) return show('off', NOT_SECURE);
        const me = mine = { session: null, out: output() };
        show('starting', '');
        try {
            const on = await isOn();
            if (mine !== me) return;
            if (!on) return end(SWITCHED_OFF);
            me.session = session({
                onStatus: s => { if (mine === me && s === 'disconnected') end(LOST); },
                onError: text => { if (mine === me) show('on', text); },
            });
            await me.session.start({ listenOnly: true, jitter, context: me.out });
            // Pressed again while it was starting: end() ran before there was anything to stop.
            if (mine !== me) return void me.session.stop();
            show('on', '');
        } catch (e) {
            if (mine === me) end(e?.message || 'The sound did not start. Try again.');
        }
    }

    return {
        press: () => mine ? end() : begin(),
        /** The page is closing. */
        stop: () => { if (mine) end(); },
        /** Back from a phone call or another app, which can pause the output. */
        wake: () => { if (mine && mine.out.state !== 'running') mine.out.resume?.()?.catch?.(() => { }); },
    };
}
