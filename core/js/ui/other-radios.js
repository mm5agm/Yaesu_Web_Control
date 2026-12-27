// The warning shown while another radio is connected in another copy of Yaesu
// Web Control or Icom Web Control on the same PC. Neither can transmit until
// one is disconnected (core/Services/TxSafety/ConnectedRadios.cs).
//
// Shared by both apps. Asks /api/other-radios, which answers { others: [names] }.
// It can be made small, but there is no "don't show again": it comes back in
// full whenever another radio is connected or a page is opened.
(function () {
    const EVERY_MS = 2000;
    let box = null, shown = '', small = false;

    function el(tag, text, css) {
        const e = document.createElement(tag);
        if (text) e.textContent = text;
        if (css) e.style.cssText = css;
        return e;
    }

    function draw(others) {
        box?.remove();
        box = null;
        if (!others.length) return;

        const names = others.join(', ');
        box = el('div', '', 'position:fixed;left:50%;transform:translateX(-50%);z-index:2900;box-sizing:border-box;' +
            'border-radius:.4rem;border:3px solid #fff;background:#a4000f;color:#fff;font-family:system-ui,sans-serif;' +
            'box-shadow:0 0 0 2px #a4000f,0 4px 18px rgba(0,0,0,.6);' +
            (small ? 'bottom:.4rem;padding:.2rem .6rem;max-width:96vw' : 'top:.6rem;padding:.8rem 1.1rem;width:min(44rem,96vw);max-height:92vh;overflow:auto'));
        box.id = 'otherRadios';
        const button = el('button', small ? 'Show warning' : 'Make this small',
            'font:600 .9rem system-ui,sans-serif;background:#fff;color:#a4000f;border:0;border-radius:.3rem;padding:.3rem .7rem;cursor:pointer');
        button.type = 'button';
        button.addEventListener('click', () => {
            small = !small;
            draw(others);
            box.querySelector('button').focus();
        });

        if (small) {
            box.setAttribute('role', 'status');
            box.append(el('span', 'Receive only: also connected: ' + names + ' ', 'font:600 .9rem system-ui,sans-serif;margin-right:.5rem'), button);
        } else {
            box.setAttribute('role', 'alert');
            box.append(
                el('div', 'RECEIVE ONLY: more than one radio is connected', 'font-size:1.3rem;font-weight:700'),
                el('p', 'Also connected: ' + names + '. All of them can listen, but none can transmit from Yaesu Web Control or Icom Web Control. ' +
                    'To transmit, first disconnect the others with their Connected button, or close their programs.', 'margin:.4rem 0'),
                el('p', 'WARNING: transmitting on one radio can destroy the receiver of another. Power gets in through the aerials, even when only one radio is connected here.', 'margin:.4rem 0;font-weight:700'),
                el('p', 'This program cannot stop a radio’s own microphone, key, foot switch, TUNE button or VOX, or another program with its own connection to the radio. ' +
                    'Never join two radios to one aerial with a plain T or splitter. If you are not sure, disconnect the aerial from the radio you are not using.', 'margin:.4rem 0'),
                button);
        }
        document.body.append(box);
    }

    async function look() {
        if (document.hidden) return;
        let others;
        try {
            const r = await fetch('/api/other-radios', { cache: 'no-store' });
            if (!r.ok) return;
            others = (await r.json()).others || [];
        } catch { return; }
        const key = others.join('\n');
        if (key === shown) return;
        shown = key;
        small = false;
        draw(others);
    }

    // Says why, when a button on this page asked to transmit and was refused. By
    // the header, not by which button: every caller of fetch is covered.
    function refused(why) {
        document.getElementById('txNotAllowed')?.remove();
        const note = el('div', why, 'position:fixed;left:50%;bottom:3rem;transform:translateX(-50%);z-index:3000;box-sizing:border-box;' +
            'max-width:min(34rem,92vw);padding:.75rem 1rem;border-radius:.4rem;border:1px solid #b58900;background:#fff3cd;color:#4d3800;' +
            'font:600 1rem system-ui,sans-serif;cursor:pointer');
        note.id = 'txNotAllowed';
        note.setAttribute('role', 'alert');
        note.addEventListener('click', () => note.remove());
        document.body.append(note);
        setTimeout(() => note.remove(), 10000);
    }

    const before = window.fetch;
    window.fetch = async function (input, init) {
        const response = await before.call(window, input, init);
        if (response.status === 409 && response.headers?.get('X-Tx-Refused'))
            response.clone().json().then(d => { if (d?.error) refused(d.error); }).catch(() => { });
        return response;
    };

    look();
    setInterval(look, EVERY_MS);
    document.addEventListener('visibilitychange', look);
})();
