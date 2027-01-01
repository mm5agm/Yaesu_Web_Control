// Quick settings: a short list of switches that are worth changing while
// operating, opened from the top bar of every GUI, so nobody has to find them
// on the Settings page first (Colin, 2027-01-01).
//
// Shared by both apps. Anything with a data-quick-settings attribute opens it.
// GET /api/quick-settings answers [{ id, label, hint, on }], only the ones this
// radio and setup have; POST { id, on } saves one. They are the Settings page's
// own settings, so a change here is ticked on a Settings page open elsewhere.
//
// <html data-quick-skip="auto-mode"> leaves a switch out on a page where it does
// nothing: RTTY Contest never follows the band plan, whatever Settings says.
(function () {
    if (window.rwcQuickSettings) return;
    const URL_ = '/api/quick-settings';
    // The box on the Settings page for each switch.
    const BOX = {
        'auto-mode': 'Settings_AutoModeChangeOnTune', 'sound-vfo': 'Settings_SoundFollowsVfo',
        'rtty-mode': 'rttyTunerSetMode', 'rtty-centre': 'rttyAutoCentreMark', 'cw-apf': 'cwReaderUseApf',
        'tx-alerts': 'Settings_TxAlertEnabled', 'alc-alert': 'Settings_TxAlertAlcEnabled',
        'n3fjp-spots': 'Settings_AcLogSendSpotCalls', 'dxkeeper-spots': 'Settings_DxKeeperSendSpotCalls',
        'detailed-log': 'Settings_DetailedLogging',
    };
    const CSS = `
.rwc-qs{position:fixed;z-index:100000;box-sizing:border-box;width:min(24rem,calc(100vw - 16px));overflow:auto;overscroll-behavior:contain;padding:12px 14px;border:1px solid #59636b;border-radius:10px;background:#20262b;color:#f3f4f2;font:400 15px/1.4 system-ui,sans-serif;letter-spacing:normal;text-transform:none;text-align:left;box-shadow:0 8px 28px rgba(0,0,0,.55);color-scheme:dark}
.rwc-qs h2{font:600 16px/1.3 system-ui,sans-serif;margin:0 0 4px;color:inherit}
.rwc-qs label{display:grid;grid-template-columns:56px 1fr;column-gap:12px;padding:8px 0;border-top:1px solid #39424a;cursor:pointer}
.rwc-qs input,.rwc-qs .sw{grid-area:1/1/3/2;box-sizing:border-box;width:56px;height:32px;margin:1px 0 0}
.rwc-qs input{opacity:0;z-index:1;cursor:pointer}
.rwc-qs .sw{display:grid;place-items:center;border:1px solid #7b868e;border-radius:6px;background:#39424a;color:#f3f4f2;font-weight:700;font-size:14px}
.rwc-qs .sw::after{content:'OFF'}
.rwc-qs input:checked+.sw{background:#19753c;border-color:#4fc47f;color:#fff}
.rwc-qs input:checked+.sw::after{content:'ON'}
.rwc-qs input:hover+.sw{border-color:#fff}
.rwc-qs input:disabled+.sw{opacity:.55}
.rwc-qs input:focus-visible+.sw{outline:3px solid #fff;outline-offset:2px}
.rwc-qs b{font-weight:600}
.rwc-qs small{grid-column:2;font-size:13px;color:#b9c1c6}
.rwc-qs p{margin:0;padding:6px 0;color:#ffe2ae}
.rwc-qs p:empty{display:none}
.rwc-qs a{display:inline-block;margin-top:8px;color:#9fd0ff}
.rwc-qs :focus-visible{outline:3px solid #fff;outline-offset:2px}`;

    let panel = null, opener = null, note = null, boxes = {};

    const el = (tag, text) => {
        const e = document.createElement(tag);
        if (text) e.textContent = text;
        return e;
    };
    const skipped = id => (document.documentElement.dataset.quickSkip || '').split(' ').includes(id);

    /** A switch has a new value: make this page follow it. */
    function apply(id, on) {
        // band-plan.js reads this at each click.
        if (id === 'auto-mode' && !skipped(id))
            window[(document.documentElement.dataset.app || 'ywc') + 'AutoModeChangeOnTune'] = on;
        if (boxes[id]) boxes[id].checked = on;
        // An open Settings page: otherwise its next Save would undo the change.
        const box = BOX[id] && document.getElementById(BOX[id]);
        if (box && box.type === 'checkbox') box.checked = on;
    }

    function close(focusBack) {
        if (!panel) return;
        panel.remove();
        panel = null;
        boxes = {};
        opener.setAttribute('aria-expanded', 'false');
        if (focusBack) opener.focus();
    }

    function place() {
        if (!panel) return;
        const r = opener.getBoundingClientRect(), w = panel.getBoundingClientRect().width, gap = 6;
        const top = Math.max(8, Math.min(r.bottom + gap, window.innerHeight - 200));
        panel.style.left = Math.max(8, Math.min(r.left, window.innerWidth - w - 8)) + 'px';
        panel.style.top = top + 'px';
        panel.style.maxHeight = (window.innerHeight - top - 8) + 'px';
    }

    async function change(s, box) {
        const on = box.checked;
        box.disabled = true;
        note.textContent = '';
        try {
            const r = await fetch(URL_, {
                method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({ id: s.id, on }),
            });
            if (!r.ok) throw new Error(String(r.status));
            apply(s.id, on);
            box.disabled = false;
            // One switch can bring in or take out another (the ALC alert).
            const list = await r.json();
            if (Array.isArray(list) && panel && boxes[s.id] === box) { draw(list); boxes[s.id]?.focus(); }
        } catch {
            box.checked = !on;
            box.disabled = false;
            if (note) note.textContent = 'That was not saved. Try again.';
        }
    }

    function draw(list) {
        for (const old of panel.rows || []) old.remove();
        boxes = {};
        panel.rows = list.filter(s => !skipped(s.id)).map(s => {
            const row = el('label'), box = el('input'), face = el('span'), hint = el('small', s.hint);
            // A real checkbox, unseen, over the ON / OFF button drawn by the style.
            box.type = 'checkbox';
            face.className = 'sw';
            face.setAttribute('aria-hidden', 'true');
            box.id = 'qs-' + s.id;
            box.checked = s.on;
            hint.id = box.id + '-hint';
            box.setAttribute('role', 'switch');
            // The name alone, then the explanation, rather than one long name.
            box.setAttribute('aria-label', s.label);
            box.setAttribute('aria-describedby', hint.id);
            box.addEventListener('change', () => change(s, box));
            row.append(box, face, el('b', s.label), hint);
            boxes[s.id] = box;
            panel.insertBefore(row, panel.end);
            return row;
        });
        place();
    }

    async function open(from) {
        close();
        opener = from;
        if (!document.getElementById('rwcQuickCss')) {
            const style = el('style', CSS);
            style.id = 'rwcQuickCss';
            document.head.append(style);
        }
        panel = el('div');
        panel.className = 'rwc-qs';
        panel.id = 'quickSettings';
        panel.tabIndex = -1;
        panel.setAttribute('role', 'dialog');
        panel.setAttribute('aria-label', 'Quick settings');
        note = el('p');
        note.setAttribute('role', 'status');
        const all = el('a', 'All settings');
        all.href = '/Settings';
        all.target = '_blank';
        all.rel = 'noopener';
        panel.end = note;
        panel.append(el('h2', 'Quick settings'), note, all);
        // Keys pressed in here are not for the radio: Space works a switch, and
        // it can also be the transmit key.
        for (const type of ['keydown', 'keyup', 'keypress']) panel.addEventListener(type, e => {
            e.stopPropagation();
            if (type === 'keydown' && e.key === 'Escape') { e.preventDefault(); close(true); }
        });
        document.body.append(panel);
        opener.setAttribute('aria-expanded', 'true');
        place();
        const mine = panel;
        panel.focus();
        try {
            const r = await fetch(URL_, { cache: 'no-store' });
            if (!r.ok) throw new Error(String(r.status));
            const list = await r.json();
            if (panel !== mine) return;
            draw(list);
            Object.values(boxes)[0]?.focus();
        } catch {
            if (panel === mine) note.textContent = 'The switches could not be read. Is the app still running?';
        }
    }

    document.addEventListener('click', e => {
        const from = e.target.closest?.('[data-quick-settings]');
        if (!from) return;
        e.preventDefault();
        if (panel && opener === from) close(true); else open(from);
    });
    document.addEventListener('pointerdown', e => {
        if (panel && !panel.contains(e.target) && !e.target.closest?.('[data-quick-settings]')) close();
    });
    document.addEventListener('keydown', e => { if (panel && e.key === 'Escape') close(true); });
    window.addEventListener('resize', place);
    window.addEventListener('rwc-quick-setting', e => { if (e.detail) apply(e.detail.id, !!e.detail.on); });

    window.rwcQuickSettings = { open, close, apply };
})();
