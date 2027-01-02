// controls-style.js - the look of the Controls page (controls-view.js). Fonts come
// from the device: the page must work on a home network with no internet.

export const CONTROLS_CSS = `
.pk{--bg:#17191b;--panel:#22262a;--key:#32383d;--line:#4a5258;--ink:#f3f4f2;--dim:#b4bbbf;--lit:#ff8a5c;--glass:#050708;
 max-width:1240px;margin:auto;padding:10px max(14px,env(safe-area-inset-right)) 24px max(14px,env(safe-area-inset-left));display:grid;gap:12px;grid-template-columns:minmax(0,1fr);
 color:var(--ink);font:500 16px/1.4 system-ui,sans-serif;-webkit-user-select:none;user-select:none;-webkit-touch-callout:none;touch-action:manipulation}
.pk *{box-sizing:border-box;min-width:0}
.pk [hidden]{display:none!important}
.pk-head{display:flex;align-items:center;gap:12px;min-height:44px}
.pk-head h1{font-size:16px;font-weight:600;margin:0;white-space:nowrap}
.pk-link{color:var(--dim);font-size:15px;flex:1}
.pk-link.bad{color:#ffb4a8;font-weight:600}
.pk-head a{color:var(--ink);background:var(--key);border:1px solid var(--line);border-radius:8px;min-height:46px;padding:4px 14px;display:inline-flex;align-items:center;text-decoration:none}
.pk-tx{background:#d3202b;color:#fff;font-weight:700;border-radius:6px;padding:4px 12px}
.pk-note{margin:0;padding:10px 14px;border-radius:8px;background:#4a3410;color:#ffe2ae}
.pk button{font:inherit;color:var(--ink);background:var(--key);border:1px solid var(--line);border-radius:8px;min-height:46px;padding:4px 6px;touch-action:manipulation;cursor:pointer}
.pk .pk-listen,.pk .pk-quick{padding:4px 14px}
.pk button[aria-pressed=true]{background:var(--lit);border-color:var(--lit);color:#1d0d05;font-weight:600}
.pk :focus-visible{outline:3px solid #fff;outline-offset:2px}
.pk .pk-vfos{display:grid;gap:8px}
.pk .pk-vfo{display:flex;align-items:center;gap:12px;background:var(--glass);border:2px solid #30363a;text-align:left;padding:6px 14px;color:#8d969b;font-weight:500}
.pk .pk-vfo[aria-pressed=true]{background:var(--glass);color:var(--ink);border-color:var(--lit)}
.pk-vfo b{font-size:20px}
.pk-vfo i{font-style:normal;font-size:15px;min-width:3.6em}
.pk-vfo span{font:600 clamp(22px,7vw,34px)/1.1 system-ui,sans-serif;font-variant-numeric:tabular-nums;flex:1;text-align:right;white-space:nowrap}
.pk-vfo[aria-pressed=true] span{font-size:clamp(32px,10vw,54px)}
.pk-tune{display:grid;align-content:start;gap:12px;justify-items:center}
.pk-dial{width:min(78vw,46vh,440px);min-width:220px;aspect-ratio:1;touch-action:none;cursor:grab;border-radius:50%;display:block}
.pk.locked .pk-dial,.pk.off .pk-dial{opacity:.35;cursor:not-allowed}
.pk-row{display:grid;gap:6px;width:100%;grid-template-columns:repeat(var(--n,3),1fr)}
.pk-nudge button{font-size:20px;min-height:54px}
.pk .pk-nudge .pk-lock{font-size:16px}
.pk h2{font-size:15px;font-weight:500;color:var(--dim);margin:0 0 6px}
.pk section{background:var(--panel);border-radius:12px;padding:12px;width:100%}
.pk-side{display:grid;gap:12px;align-content:start}
.pk .rp-slider+.rp-slider,.pk .pk-toggle+.rp-slider{margin-top:8px}
.pk .pk-toggle{display:block;width:100%;margin-top:14px}
.pk .rp-slider.idle{opacity:.45}
.pk .rp-sl-head{display:flex;justify-content:space-between;font-variant-numeric:tabular-nums}
.pk .rp-sl-line{display:grid;grid-template-columns:48px minmax(0,1fr) 48px;gap:22px;align-items:center}
.pk .rp-sl-step{font-size:20px}
.pk .rp-sl-track{position:relative;height:46px;touch-action:pan-y;cursor:pointer;border-radius:8px}
.pk .rp-sl-groove,.pk .rp-sl-fill{position:absolute;top:18px;height:10px;border-radius:5px;pointer-events:none}
.pk .rp-sl-groove{left:0;right:0;background:#0d0f10}
.pk .rp-sl-fill{background:var(--lit)}
.pk .rp-sl-cap{position:absolute;top:7px;width:32px;height:32px;margin-left:-16px;border-radius:50%;background:#e8eaea;pointer-events:none}
.pk .held .rp-sl-cap{background:#fff;box-shadow:0 0 0 5px rgba(255,138,92,.5)}
@media(max-width:559px){.pk-head{flex-wrap:wrap}.pk-link{flex:1 1 45%}.pk-head a,.pk-head button{flex:1 1 26%;justify-content:center;padding:4px 6px}}
@media(max-width:759px){.pk .pk-swap{display:none}.pk-side{order:3}}
@media(min-width:760px){
 .pk{grid-template-columns:minmax(0,1fr) minmax(0,1fr)}
 .pk-head,.pk-note,.pk .pk-vfos{grid-column:1/-1}
 .pk .pk-vfos{grid-template-columns:repeat(auto-fit,minmax(300px,1fr))}
 .pk-vfo[aria-pressed=true] span{font-size:clamp(32px,4.6vw,54px)}
 .pk.left .pk-tune{order:-1}.pk.left .pk-head,.pk.left .pk-note,.pk.left .pk-vfos{order:-2}
 .pk-dial{width:min(42vw,54vh,480px)}
}
/* A phone on its side: too short for the dial under the frequencies. */
@media(min-width:560px) and (max-height:480px){
 .pk{grid-template-columns:minmax(0,1fr) minmax(0,1fr)}.pk-side{order:0}
 .pk-head,.pk-note,.pk .pk-vfos{grid-column:1/-1}
 .pk .pk-vfos{grid-template-columns:1fr 1fr}.pk-vfo span,.pk-vfo[aria-pressed=true] span{font-size:26px}
 .pk-dial{width:min(42vw,62vh)}
}
`;
