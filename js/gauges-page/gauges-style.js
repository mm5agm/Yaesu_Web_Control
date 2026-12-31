// gauges-style.js - the look of the Gauges page (gauges-page.js). Fonts come from
// the device: the page must work on a home network with no internet.

export const GAUGES_CSS = `
.gp{--bg:#17191b;--panel:#22262a;--key:#32383d;--line:#4a5258;--ink:#f3f4f2;--dim:#b4bbbf;--lit:#ff8a5c;
 height:100vh;height:100dvh;box-sizing:border-box;display:grid;grid-template-rows:auto minmax(0,1fr) auto;gap:10px;border:5px solid transparent;
 padding:10px max(16px,env(safe-area-inset-right)) max(10px,env(safe-area-inset-bottom)) max(16px,env(safe-area-inset-left));
 background:var(--bg);color:var(--ink);font:500 16px/1.4 system-ui,sans-serif;overflow:hidden;-webkit-user-select:none;user-select:none;-webkit-touch-callout:none}
.gp *{box-sizing:border-box;min-width:0}
.gp [hidden]{display:none!important}
.gp.tx{border-color:#d3202b}
.gp header{display:flex;flex-wrap:wrap;align-items:center;gap:4px 18px;font-variant-numeric:tabular-nums}
.gp h1{font-size:16px;font-weight:600;margin:0}
.gp-freq{font-size:clamp(28px,6vw,56px);font-weight:600;line-height:1.1;white-space:nowrap}
.gp-mode{font-size:clamp(18px,2.6vw,26px);color:var(--dim)}
.gp-tx{background:#d3202b;color:#fff;font-weight:700;font-size:clamp(18px,2.6vw,26px);border-radius:6px;padding:2px 16px;visibility:hidden}
.gp.tx .gp-tx{visibility:visible}
.gp-link{color:#ffb4a8;font-weight:600}
.gp-utc{margin-left:auto;font-size:clamp(20px,3.4vw,34px);font-weight:600;white-space:nowrap}
.gp-utc small{font-size:.55em;color:var(--dim);font-weight:500}
.gp-set{display:grid;gap:10px;grid-template-columns:repeat(var(--c,2),minmax(0,1fr));grid-auto-rows:minmax(0,1fr)}
.gp button,.gp a{font:inherit;color:var(--ink);background:var(--key);border:1px solid var(--line);border-radius:8px;min-height:46px;padding:4px 14px;cursor:pointer;touch-action:manipulation}
.gp a{display:inline-flex;align-items:center;text-decoration:none}
.gp button[aria-pressed=true]{background:var(--lit);border-color:var(--lit);color:#1d0d05;font-weight:600}
.gp :focus-visible{outline:3px solid #fff;outline-offset:2px}
.gp .gp-set button{--face:#050708;--mark:#f3f4f2;--soft:#aeb6ba;--needle:#ff8a5c;--g:#2fae5b;--y:#e8b923;--r:#e5383b;
 background:var(--face);border:2px solid #30363a;border-radius:12px;padding:4px;height:100%;min-height:0;overflow:hidden}
.gp.lit .gp-set button{--face:#f7e6b8;--mark:#1c1710;--soft:#54492f;--needle:#b5121b;--g:#1c7c3c;--y:#b57a00;--r:#c4161c;border-color:#c9b57e}
.gp-set button:focus-visible{outline-offset:-4px}
.gp.lit .gp-set button:focus-visible{outline-color:#1c1710}
.gp-set svg{display:block;width:100%;height:100%;font-family:system-ui,sans-serif;font-variant-numeric:tabular-nums}
.gp.down .gp-set svg{opacity:.45}
.gp footer{display:flex;flex-wrap:wrap;gap:8px;align-items:center;justify-content:flex-end}
.gp footer p{margin:0;color:var(--dim);font-size:14px;flex:1 1 150px}
.gp.away footer{display:none}
.gp.away,.gp.away .gp-set button{cursor:none}
.gp dialog{color:var(--ink);background:var(--panel);border:1px solid var(--line);border-radius:12px;padding:18px;width:min(460px,92vw);max-height:92vh;overflow:auto}
.gp dialog::backdrop{background:#000a}
.gp h2{font-size:20px;margin:0 0 12px}
.gp h3{font-size:15px;font-weight:500;color:var(--dim);margin:14px 0 6px}
.gp-row{display:grid;grid-template-columns:repeat(3,1fr);gap:8px}
.gp .gp-done{width:100%;margin-top:18px}
@media (max-height:480px){.gp{gap:6px;padding-top:4px;padding-bottom:4px}.gp-freq{font-size:26px}.gp button,.gp a{min-height:40px}}
`;
