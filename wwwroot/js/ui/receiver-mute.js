// The RX button and MUTED badge of each receiver on Classic and Experimental
// (Pages/Shared/_ReceiverOnButton.cshtml), FTdx101MP and D only. Both pages'
// site.js pass the radio's state in with show().
window.receiverMute = (() => {
    const isOn = { A: true, B: true };

    function show(vfo, on) {
        isOn[vfo] = !!on;
        draw(vfo);
    }

    // On its own for the Experimental page, where the state can arrive before
    // the VFO panel exists (initVfoPanel in _FlexScripts.cshtml).
    function draw(vfo) {
        const btn = document.getElementById('rxOnBtn' + vfo);
        const badge = document.getElementById('rxMutedBadge' + vfo);
        if (btn) {
            btn.setAttribute('aria-pressed', String(isOn[vfo]));
            btn.classList.toggle('btn-light', isOn[vfo]);
            btn.classList.toggle('btn-outline-light', !isOn[vfo]);
        }
        if (badge) badge.textContent = isOn[vfo] ? '' : 'MUTED';
    }

    // The button follows the radio's answer, which comes back over the hub.
    async function toggle(vfo) {
        try {
            await fetch(`/api/cat/receiver/${vfo.toLowerCase()}`, {
                method: 'POST', headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify({ on: !isOn[vfo] }),
            });
        } catch (e) { console.error('receiver on/off error:', e); }
    }

    return { show, draw, toggle };
})();
