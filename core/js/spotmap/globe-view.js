// Radio Web Control - Spot Map globe: the Earth as a ball you can turn.
// Edit it here, in the core, never in a wwwroot copy.
//
// Leaflet only does flat maps, so the globe is its own view, laid over the
// flat one. spot-map-page.js hands it the same spots, colours and popups.
//
//   The ball     WebGL 2. One picture of the whole world (the chosen map's
//                tiles, or the Countries map drawn here) is wrapped round a
//                sphere worked out pixel by pixel, with the night side shaded.
//   On top of it a plain 2D canvas: borders, names, paths and spots, so they
//                stay sharp at any zoom and don't turn with the picture.
//
// The sphere has radius 1. A place is a unit vector: x to 0 E, y to 90 E,
// z to the north pole.

import { SEA_COLOUR, COUNTRY_COLOURS, tileUrl } from './base-maps.js';
import { borderLines } from './map-overlays.js';

const RAD = Math.PI / 180;
const TEX = 4096;                   // the world picture: 16 x 16 tiles (zoom 4)
const HIT = 16;                     // pixels round a dot that hover and click it
const MIN_ZOOM = 0.6, MAX_ZOOM = 12;
const MERC_LAT = 85.0511;           // where web map tiles stop

export const toVec = (lat, lon) => {
    const c = Math.cos(lat * RAD);
    return [c * Math.cos(lon * RAD), c * Math.sin(lon * RAD), Math.sin(lat * RAD)];
};

/** The view's three axes, as vectors: right, up and towards you, for a globe
 *  turned so that lat, lon is in the middle and north is up. */
export function viewAxes(lat, lon) {
    const sa = Math.sin(lat * RAD), ca = Math.cos(lat * RAD), so = Math.sin(lon * RAD), co = Math.cos(lon * RAD);
    return { right: [-so, co, 0], up: [-sa * co, -sa * so, ca], out: [ca * co, ca * so, sa] };
}

/** Where v is seen: x right, y up, z towards you (below 0 is round the back). */
export const toView = (a, v) => [
    a.right[0] * v[0] + a.right[1] * v[1],
    a.up[0] * v[0] + a.up[1] * v[1] + a.up[2] * v[2],
    a.out[0] * v[0] + a.out[1] * v[1] + a.out[2] * v[2],
];

/** The place under x, y on the disc (radius 1, y up) as [lat, lon], or null off it. */
export function fromView(a, x, y) {
    const r2 = x * x + y * y;
    if (r2 > 1) return null;
    const z = Math.sqrt(1 - r2);
    const v = [0, 1, 2].map(i => x * a.right[i] + y * a.up[i] + z * a.out[i]);
    return [Math.asin(Math.max(-1, Math.min(1, v[2]))) / RAD, Math.atan2(v[1], v[0]) / RAD];
}

/** How far above the ground (in Earth radii) a path's point i of n is drawn:
 *  a low arch, higher for a longer path, so paths stand off the ball. */
export function arch(i, n, angle) {
    return Math.min(0.22, angle * 0.07) * Math.sin(Math.PI * i / n);
}

const mercY = lat => {
    const s = Math.sin(Math.max(-MERC_LAT, Math.min(MERC_LAT, lat)) * RAD);
    return 0.5 - Math.log((1 + s) / (1 - s)) / (4 * Math.PI);
};

const VERT = `#version 300 es
in vec2 p; void main() { gl_Position = vec4(p, 0., 1.); }`;
const FRAG = `#version 300 es
precision highp float;
uniform vec2 size; uniform float radius; uniform vec3 right, up, outward, sun, nightColour;
uniform float night; uniform sampler2D world; uniform bool ready;
out vec4 colour;
const float PI = 3.14159265;
float hash(vec2 p) { vec3 q = fract(vec3(p.xyx) * .1031); q += dot(q, q.yzx + 33.33); return fract((q.x + q.y) * q.z); }
void main() {
    vec2 q = (gl_FragCoord.xy - size * .5) / radius;
    float r = length(q);
    // Space: near black, a few stars, and a thin blue glow round the Earth.
    vec2 cell = floor(gl_FragCoord.xy / 2.);
    float star = step(.9988, hash(cell)) * (.15 + .7 * hash(cell + 71.));
    vec3 space = vec3(.016, .024, .05) + star + vec3(.25, .5, .95) * .55 * exp(-max(r - 1., 0.) * 22.);
    float z = sqrt(max(0., 1. - r * r));
    vec3 v = normalize(q.x * right + q.y * up + z * outward);
    float s = clamp(v.z, -.99627, .99627);                 // tiles stop at 85.05 degrees
    vec2 uv = vec2(atan(v.y, v.x) / (2. * PI) + .5, .5 - log((1. + s) / (1. - s)) / (4. * PI));
    // At 180 degrees u jumps from 1 to 0: take the slope that doesn't see the
    // jump, or a thin line shows there.
    float u2 = fract(uv.x + .5);
    vec2 dx = dFdx(uv), dy = dFdy(uv);
    float ax = dFdx(u2), ay = dFdy(u2);
    if (abs(ax) < abs(dx.x)) dx.x = ax;
    if (abs(ay) < abs(dy.x)) dy.x = ay;
    vec3 c = ready ? textureGrad(world, uv, dx, dy).rgb : vec3(.1, .16, .24);
    float dark = night * smoothstep(.04, -.1, dot(v, sun));
    c = mix(c, nightColour, dark);
    c *= .72 + .28 * smoothstep(0., .55, z);               // rounder towards the edge
    float edge = fwidth(r);
    colour = vec4(mix(c, space, smoothstep(1. - edge, 1. + edge * .5, r)), 1.);
}`;

export const globeSupported = () => {
    try {
        const gl = document.createElement('canvas').getContext('webgl2');
        gl?.getExtension('WEBGL_lose_context')?.loseContext();
        return !!gl;
    } catch { return false; }
};

/**
 * The globe inside box. Options:
 *   view            { lat, lon, zoom } to start with
 *   onView(view)    the view was changed by hand: remember it
 *   onEmptyClick(ll)  a click off the spots: HTML for a popup there, or ''
 */
export function createGlobe(box, { view = {}, onView = () => {}, onEmptyClick = () => '' } = {}) {
    box.innerHTML = `<canvas class="sm-gball"></canvas><canvas class="sm-gtop" tabindex="0"
        aria-label="Globe with the spots. Drag or use the arrow keys to turn it, plus and minus to zoom."></canvas>
        <div class="sm-gzoom"><button type="button" aria-label="Zoom in">+</button><button type="button" aria-label="Zoom out">&minus;</button></div>
        <div class="sm-gtip" hidden></div>
        <div class="sm-gpop" hidden><button type="button" class="sm-gclose" aria-label="Close">&times;</button><div></div></div>`;
    const [ball, top] = box.querySelectorAll('canvas');
    const tip = box.querySelector('.sm-gtip'), pop = box.querySelector('.sm-gpop');
    const ctx = top.getContext('2d');
    const at = { lat: view.lat ?? 20, lon: view.lon ?? 0, zoom: view.zoom ?? 1 };
    let w = 0, h = 0, dpr = 1, radius = 1, axes = viewAxes(at.lat, at.lon);
    let spots = [], overlay = {}, base = null, countries = null, byNameZoom = [], borders = [], regionSrc = null, regions = [];
    let hover = null, popAt = null, frame = 0;

    // ---- The ball ----
    let gl = null, uniforms = {}, ready = false;
    const picture = document.createElement('canvas');
    function startGl() {
        gl = ball.getContext('webgl2', { alpha: false, antialias: false });
        if (!gl) return;
        const prog = gl.createProgram();
        for (const [type, src] of [[gl.VERTEX_SHADER, VERT], [gl.FRAGMENT_SHADER, FRAG]]) {
            const sh = gl.createShader(type);
            gl.shaderSource(sh, src);
            gl.compileShader(sh);
            if (!gl.getShaderParameter(sh, gl.COMPILE_STATUS) && !gl.isContextLost()) throw new Error(gl.getShaderInfoLog(sh));
            gl.attachShader(prog, sh);
        }
        gl.linkProgram(prog);
        gl.useProgram(prog);
        gl.bindBuffer(gl.ARRAY_BUFFER, gl.createBuffer());
        gl.bufferData(gl.ARRAY_BUFFER, new Float32Array([-1, -1, 3, -1, -1, 3]), gl.STATIC_DRAW);
        const p = gl.getAttribLocation(prog, 'p');
        gl.enableVertexAttribArray(p);
        gl.vertexAttribPointer(p, 2, gl.FLOAT, false, 0, 0);
        uniforms = Object.fromEntries(['size', 'radius', 'right', 'up', 'outward', 'sun', 'nightColour', 'night', 'ready']
            .map(n => [n, gl.getUniformLocation(prog, n)]));
        gl.bindTexture(gl.TEXTURE_2D, gl.createTexture());
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_S, gl.REPEAT);
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_WRAP_T, gl.CLAMP_TO_EDGE);
        gl.texParameteri(gl.TEXTURE_2D, gl.TEXTURE_MIN_FILTER, gl.LINEAR_MIPMAP_LINEAR);
        const aniso = gl.getExtension('EXT_texture_filter_anisotropic');   // sharper near the edge
        if (aniso) gl.texParameterf(gl.TEXTURE_2D, aniso.TEXTURE_MAX_ANISOTROPY_EXT, Math.min(8, gl.getParameter(aniso.MAX_TEXTURE_MAX_ANISOTROPY_EXT)));
    }
    function upload() {
        if (!gl || gl.isContextLost()) return;
        gl.texImage2D(gl.TEXTURE_2D, 0, gl.RGBA, gl.RGBA, gl.UNSIGNED_BYTE, picture);
        gl.generateMipmap(gl.TEXTURE_2D);
        ready = true;
        redraw();
    }
    ball.addEventListener('webglcontextlost', e => { e.preventDefault(); ready = false; });
    ball.addEventListener('webglcontextrestored', () => { startGl(); upload(); });

    // ---- The world picture ----
    let job = 0;                    // goes up with each map, so a slow tile can't land on the next one
    function drawCountries(c, lakes) {
        const X = lon => (lon + 180) / 360 * TEX, Y = lat => mercY(lat) * TEX;
        const fill = (rings, colour) => {
            c.fillStyle = colour;
            for (const ring of rings) {
                c.beginPath();
                for (const [la, lo] of ring) c.lineTo(X(lo), Y(la));
                c.fill();
            }
        };
        c.fillStyle = SEA_COLOUR;
        c.fillRect(0, 0, TEX, TEX);
        for (const k of countries) fill(k.rings, k.cc === 'AQ' ? '#f4f7fa' : COUNTRY_COLOURS[k.colour - 1]);
        for (const rings of lakes) fill(rings, SEA_COLOUR);
    }
    const loadTile = (service, z, x, y) => new Promise(done => {
        const img = new Image();
        img.crossOrigin = 'anonymous';
        img.onload = () => done(img);
        img.onerror = () => done(null);
        // The query keeps it apart from the flat map's copy in the browser's
        // cache, which was fetched without permission to draw it on a canvas.
        img.src = tileUrl(service).replace('{z}', z).replace('{y}', y).replace('{x}', x) + '?globe=1';
    });
    async function drawTiles(c, service, mine) {
        // Quickly at zoom 2, then sharp at zoom 4.
        for (const z of [2, 4]) {
            const n = 2 ** z, px = TEX / n, todo = [];
            for (let y = 0; y < n; y++) for (let x = 0; x < n; x++) todo.push([x, y]);
            let drawn = 0;
            await Promise.all(Array.from({ length: 12 }, async () => {
                while (todo.length && mine === job) {
                    const [x, y] = todo.shift();
                    const img = await loadTile(service, z, x, y);
                    if (!img || mine !== job) continue;
                    c.drawImage(img, x * px, y * px, px, px);
                    drawn++;
                }
            }));
            if (mine !== job) return;
            if (drawn) upload();
        }
    }
    function setMap(newBase, data) {
        if (data && data.countries !== countries) {
            countries = data.countries;
            byNameZoom = [...countries].sort((a, b) => a.labelZoom - b.labelZoom);   // the big ones first
            borders = countries.flatMap(k => k.rings.flatMap(borderLines)).map(toLine);
        }
        if (newBase === base && ready) { redraw(); return; }
        base = newBase;
        const mine = ++job;
        picture.width = picture.height = TEX;
        const c = picture.getContext('2d');
        if (!base.countries) drawTiles(c, base.tiles[0][0], mine);
        else if (countries) { drawCountries(c, data.lakes); upload(); }
        redraw();
    }

    // ---- What goes on top ----
    const toLine = pts => {
        const v = new Float32Array(pts.length * 3);
        pts.forEach(([la, lo], i) => v.set(toVec(la, lo), i * 3));
        return v;
    };
    const sx = x => w / 2 + x * radius, sy = y => h / 2 - y * radius;
    // Adds a line to the current canvas path, leaving out what is round the back.
    function trace(v, lift = null) {
        const { right: R, up: U, out: O } = axes;
        let pen = false;
        for (let i = 0, k = 0; i < v.length; i += 3, k++) {
            const m = lift ? 1 + lift[k] : 1;
            const x = (R[0] * v[i] + R[1] * v[i + 1]) * m;
            const y = (U[0] * v[i] + U[1] * v[i + 1] + U[2] * v[i + 2]) * m;
            const z = O[0] * v[i] + O[1] * v[i + 1] + O[2] * v[i + 2];
            // A path high above the ground can still be seen past the edge.
            if (z < 0 && !(lift && x * x + y * y > 1)) { pen = false; continue; }
            if (pen) ctx.lineTo(sx(x), sy(y)); else ctx.moveTo(sx(x), sy(y));
            pen = true;
        }
    }
    function strokeAll(lines, colour, width) {
        ctx.beginPath();
        for (const l of lines) trace(l);
        ctx.strokeStyle = colour;
        ctx.lineWidth = width;
        ctx.stroke();
    }
    // Names never overprint each other: the first one drawn keeps the space.
    let taken = [];
    function label(text, lat, lon, light, size = 12, colour = null) {
        const [x, y, z] = toView(axes, toVec(lat, lon));
        if (z < 0.25) return;       // squashed at the edge: no room for a name
        const px = sx(x), py = sy(y);
        if (px < -100 || py < -20 || px > w + 100 || py > h + 20) return;
        ctx.font = `600 ${size}px system-ui, sans-serif`;
        const half = ctx.measureText(text).width / 2 + 2, tall = size / 2 + 1;
        if (taken.some(t => Math.abs(t[0] - px) < t[2] + half && Math.abs(t[1] - py) < t[3] + tall)) return;
        taken.push([px, py, half, tall]);
        ctx.lineWidth = 3;
        ctx.strokeStyle = light ? 'rgba(255,255,255,.85)' : 'rgba(0,0,0,.8)';
        ctx.strokeText(text, px, py);
        ctx.fillStyle = colour ?? (light ? '#20242c' : '#f2f5f9');
        ctx.fillText(text, px, py);
    }
    let gridLines = null;
    function drawGrid(light) {
        if (!gridLines) {
            gridLines = [];
            for (let lon = -180; lon < 180; lon += 20) gridLines.push(toLine(Array.from({ length: 61 }, (_, i) => [-90 + i * 3, lon])));
            for (let lat = -80; lat < 90; lat += 10) gridLines.push(toLine(Array.from({ length: 121 }, (_, i) => [lat, -180 + i * 3])));
        }
        strokeAll(gridLines, light ? 'rgba(67,38,184,.5)' : 'rgba(157,140,255,.6)', 1);
        for (let i = 0; i < 18; i++) for (let j = 0; j < 18; j++) {
            label(String.fromCharCode(65 + i, 65 + j), -85 + j * 10, -170 + i * 20, light, 13, light ? '#4326b8' : '#c9bfff');
        }
    }
    function dot(s) {
        const [x, y, z] = toView(axes, s.vec);
        s.x = sx(x); s.y = sy(y); s.front = z > 0;
        if (!s.front) return;
        const r = (s.size ?? (s.fresh ? 11 : 7)) * (s.scale?.(Math.log2(2 * Math.PI * radius / 256)) ?? 1);
        ctx.beginPath();
        ctx.arc(s.x, s.y, r, 0, 2 * Math.PI);
        ctx.fillStyle = s.col;
        if (s.approx) {
            ctx.save();
            ctx.globalAlpha = 0.2; ctx.fill(); ctx.globalAlpha = 0.5;
            ctx.strokeStyle = '#000'; ctx.lineWidth = 4; ctx.stroke(); ctx.globalAlpha = 1;
            ctx.setLineDash([3, 3]); ctx.strokeStyle = s.col; ctx.lineWidth = 2; ctx.stroke();
            ctx.restore();
            return;
        }
        ctx.fill();
        ctx.strokeStyle = s.fresh ? '#fff' : '#111'; ctx.lineWidth = s.fresh ? 2 : 1; ctx.stroke();
        ctx.beginPath();
        ctx.arc(s.x, s.y, r + 1.5, 0, 2 * Math.PI);
        ctx.strokeStyle = 'rgba(0,0,0,.8)'; ctx.lineWidth = 2; ctx.stroke();
    }
    function place(el, x, y, gap) {
        const bw = el.offsetWidth, bh = el.offsetHeight;
        const above = y - gap - bh >= 4;
        el.style.left = Math.max(4, Math.min(w - bw - 4, x - bw / 2)) + 'px';
        el.style.top = Math.max(4, above ? y - gap - bh : Math.min(h - bh - 4, y + gap)) + 'px';
    }

    function paint() {
        frame = 0;
        if (box.hidden || !w || !h) return;
        radius = Math.min(w, h) * 0.46 * at.zoom;
        axes = viewAxes(at.lat, at.lon);
        const light = base?.tone === 'light';
        if (gl && !gl.isContextLost()) {
            gl.viewport(0, 0, ball.width, ball.height);
            gl.uniform2f(uniforms.size, ball.width, ball.height);
            gl.uniform1f(uniforms.radius, radius * dpr);
            gl.uniform3fv(uniforms.right, axes.right);
            gl.uniform3fv(uniforms.up, axes.up);
            gl.uniform3fv(uniforms.outward, axes.out);
            gl.uniform3fv(uniforms.sun, toVec(...(overlay.sun ?? [0, 0])));
            gl.uniform3fv(uniforms.nightColour, base?.tone === 'dark' ? [0, 0, 0] : [0.027, 0.071, 0.22]);
            gl.uniform1f(uniforms.night, overlay.sun && base ? base.night : 0);
            gl.uniform1i(uniforms.ready, ready ? 1 : 0);
            gl.drawArrays(gl.TRIANGLES, 0, 3);
        }
        ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
        ctx.clearRect(0, 0, w, h);
        ctx.lineJoin = 'round';
        ctx.textAlign = 'center';
        ctx.textBaseline = 'middle';
        strokeAll(borders, light ? 'rgba(74,64,56,.75)' : 'rgba(225,232,242,.45)', light ? 0.8 : 0.7);
        // The flat map's zoom that would show the middle at about this size:
        // names and states come in at the same point on both.
        const mapZoom = Math.log2(2 * Math.PI * radius / 256);
        if (overlay.regions !== regionSrc) {
            regionSrc = overlay.regions;
            regions = (regionSrc ?? []).flatMap(r => r.rings.map(toLine));
        }
        taken = [];
        const states = regions.length > 0 && mapZoom >= 3.5;
        if (states) strokeAll(regions, light ? 'rgba(58,66,80,.55)' : 'rgba(230,235,242,.45)', 0.7);
        if (overlay.sun) {
            // The grey line itself: the circle at right angles to the sun.
            const s = viewAxes(...overlay.sun), line = new Float32Array(183 * 3);
            for (let i = 0; i < 183; i++) {
                const c = Math.cos(i * 2 * RAD), d = Math.sin(i * 2 * RAD);
                for (let k = 0; k < 3; k++) line[i * 3 + k] = c * s.right[k] + d * s.up[k];
            }
            strokeAll([line], 'rgba(255,210,61,.6)', 1.5);
            const [x, y, z] = toView(axes, s.out);
            if (z > 0) { ctx.font = '22px system-ui'; ctx.fillStyle = '#ffd23d'; ctx.fillText('☀', sx(x), sy(y)); }
        }
        // A map with its names in the picture (Atlas, Topographic) needs no more.
        if (countries && base && base.tiles?.length !== 1) {
            const named = states ? new Set(regionSrc.map(r => r.cc)) : null;
            for (const k of byNameZoom) if (mapZoom >= k.labelZoom - 0.2 && !named?.has(k.cc)) label(k.name, k.lat, k.lon, light);
            if (states) for (const r of regionSrc) label(mapZoom >= 5 || !r.abbr ? r.name : r.abbr, r.lat, r.lon, light, 11);
        }
        if (overlay.grid) drawGrid(light);
        for (const s of spots) {
            if (!s.line) continue;
            ctx.beginPath();
            trace(s.line, s.lift);
            ctx.setLineDash([]);
            ctx.strokeStyle = `rgba(0,0,0,${s.fresh ? 0.55 : 0.3})`; ctx.lineWidth = s.fresh ? 4.5 : 3; ctx.stroke();
            ctx.setLineDash(s.approx ? [4, 6] : []);
            ctx.strokeStyle = s.col; ctx.lineWidth = s.fresh ? 2.2 : 1.6; ctx.stroke();
            ctx.setLineDash([]);
        }
        if (overlay.home) {
            const [x, y, z] = toView(axes, toVec(...overlay.home));
            if (z > 0) {
                ctx.beginPath(); ctx.arc(sx(x), sy(y), 9, 0, 2 * Math.PI);
                ctx.fillStyle = '#ffd23d'; ctx.fill(); ctx.strokeStyle = '#fff'; ctx.lineWidth = 2; ctx.stroke();
            }
        }
        for (const s of spots) dot(s);
        if (popAt) {
            const [x, y, z] = toView(axes, toVec(...popAt.ll));
            pop.style.visibility = z > 0 ? '' : 'hidden';
            place(pop, sx(x), sy(y), 14);
        }
        showTip();
    }
    function redraw() { if (!frame) frame = requestAnimationFrame(paint); }

    // ---- Tooltip and popup ----
    function showTip() {
        const s = hover && spots.find(q => q.key === hover);
        tip.hidden = !s?.front || popAt?.key === hover;
        if (tip.hidden) return;
        if (tip.dataset.text !== s.tip) { tip.innerHTML = s.tip; tip.dataset.text = s.tip; }
        place(tip, s.x, s.y, 16);
    }
    function openPopup(html, ll, key = '') {
        if (!html) return;
        pop.lastElementChild.innerHTML = html;
        pop.hidden = false;
        popAt = { ll, key };
        redraw();
    }
    function closePopup() { pop.hidden = true; popAt = null; redraw(); }
    pop.querySelector('.sm-gclose').addEventListener('click', closePopup);

    // ---- Turning, zooming and clicking ----
    const clampView = () => {
        at.lat = Math.max(-89, Math.min(89, at.lat));
        at.lon = ((at.lon + 180) % 360 + 360) % 360 - 180;
        at.zoom = Math.max(MIN_ZOOM, Math.min(MAX_ZOOM, at.zoom));
    };
    let flight = 0, saveTimer = 0;
    function changed() {
        flight++;                   // a hand on the globe stops any turn under way
        clampView();
        redraw();
        clearTimeout(saveTimer);
        saveTimer = setTimeout(() => onView({ ...at }), 300);
    }
    function flyTo(lat, lon, zoom = at.zoom) {
        const from = { ...at }, mine = ++flight, t0 = performance.now();
        const dLon = ((lon - from.lon) % 360 + 540) % 360 - 180;
        const ms = matchMedia('(prefers-reduced-motion: reduce)').matches ? 0 : 600;
        const step = () => {
            if (mine !== flight) return;
            const t = ms ? Math.min(1, (performance.now() - t0) / ms) : 1, e = t * t * (3 - 2 * t);
            at.lat = from.lat + (lat - from.lat) * e;
            at.lon = from.lon + dLon * e;
            at.zoom = from.zoom * (zoom / from.zoom) ** e;
            clampView();
            redraw();
            if (t < 1) requestAnimationFrame(step); else onView({ ...at });
        };
        step();
    }
    const spotAt = (x, y) => {
        let best = null, d = HIT;
        for (const s of spots) {
            if (!s.front) continue;
            const q = Math.hypot(s.x - x, s.y - y);
            if (q <= d) { best = s; d = q; }
        }
        return best;
    };
    const point = e => { const r = top.getBoundingClientRect(); return [e.clientX - r.left, e.clientY - r.top]; };
    const down = new Map();         // pointer id -> last place, for dragging and pinching
    let moved = 0;
    top.addEventListener('pointerdown', e => {
        if (e.button > 0) return;
        top.setPointerCapture(e.pointerId);
        if (!down.size) moved = 0;
        down.set(e.pointerId, point(e));
    });
    top.addEventListener('pointermove', e => {
        const p = point(e), last = down.get(e.pointerId);
        if (!last) {
            const s = spotAt(...p);
            top.style.cursor = s ? 'pointer' : '';
            if ((s?.key ?? null) !== hover) { hover = s?.key ?? null; showTip(); }
            return;
        }
        const dx = p[0] - last[0], dy = p[1] - last[1];
        moved += Math.hypot(dx, dy);
        if (down.size === 2) {
            const other = [...down].find(([id]) => id !== e.pointerId)[1];
            const was = Math.hypot(last[0] - other[0], last[1] - other[1]);
            if (was > 10) at.zoom *= Math.hypot(p[0] - other[0], p[1] - other[1]) / was;
        }
        down.set(e.pointerId, p);
        if (moved < 4) return;
        const k = 1 / (RAD * radius * down.size);
        at.lon -= dx * k / Math.max(0.2, Math.cos(at.lat * RAD));
        at.lat += dy * k;
        hover = null;
        changed();
    });
    const release = e => { down.delete(e.pointerId); };
    top.addEventListener('pointerup', release);
    top.addEventListener('pointercancel', release);
    top.addEventListener('pointerleave', () => { if (!down.size) { hover = null; showTip(); } });
    top.addEventListener('click', e => {
        if (moved >= 4) return;
        const [x, y] = point(e), s = spotAt(x, y);
        if (s) { openPopup(s.popup?.(), s.ll, s.key); return; }
        if (popAt) { closePopup(); return; }
        const ll = fromView(axes, (x - w / 2) / radius, (h / 2 - y) / radius);
        if (ll) openPopup(onEmptyClick(ll), ll);
    });
    top.addEventListener('dblclick', e => {
        const s = spotAt(...point(e));
        if (s?.onDouble) { openPopup(s.popup?.(), s.ll, s.key); s.onDouble(); }
    });
    top.addEventListener('contextmenu', e => {
        e.preventDefault();
        spotAt(...point(e))?.onContext?.();
    });
    box.addEventListener('wheel', e => {
        e.preventDefault();
        at.zoom *= Math.exp(-Math.max(-200, Math.min(200, e.deltaY * (e.deltaMode ? 30 : 1))) * 0.0015);
        changed();
    }, { passive: false });
    const [zoomIn, zoomOut] = box.querySelectorAll('.sm-gzoom button');
    zoomIn.addEventListener('click', () => flyTo(at.lat, at.lon, Math.min(MAX_ZOOM, at.zoom * 1.5)));
    zoomOut.addEventListener('click', () => flyTo(at.lat, at.lon, Math.max(MIN_ZOOM, at.zoom / 1.5)));
    top.addEventListener('keydown', e => {
        const step = 12 / at.zoom;
        const act = {
            ArrowLeft: () => { at.lon -= step; }, ArrowRight: () => { at.lon += step; },
            ArrowUp: () => { at.lat += step; }, ArrowDown: () => { at.lat -= step; },
            '+': () => { at.zoom *= 1.25; }, '=': () => { at.zoom *= 1.25; }, '-': () => { at.zoom /= 1.25; },
            Escape: closePopup,
        }[e.key];
        if (!act) return;
        e.preventDefault();
        e.stopPropagation();
        act();
        changed();
    });

    function resize() {
        w = box.clientWidth; h = box.clientHeight;
        dpr = Math.min(2, window.devicePixelRatio || 1);
        for (const c of [ball, top]) { c.width = Math.round(w * dpr); c.height = Math.round(h * dpr); }
        paint();                    // now: a resized canvas is blank until it is painted
    }
    startGl();
    new ResizeObserver(resize).observe(box);

    return {
        setMap,
        /** Spots: [{ key, ll, path, col, fresh, size, approx, tip, popup(), onDouble, onContext }] */
        setSpots(list) {
            spots = list.map(s => {
                const n = s.path ? s.path.length - 1 : 0;
                const line = n > 0 ? toLine(s.path) : null;
                // The path's points are evenly spaced: its length is n equal steps.
                const a = line?.subarray(0, 3), b = line?.subarray(3, 6);
                const angle = line ? n * Math.acos(Math.max(-1, Math.min(1, a[0] * b[0] + a[1] * b[1] + a[2] * b[2]))) : 0;
                return { ...s, vec: toVec(...s.ll), line, lift: line ? Float32Array.from(s.path, (_, i) => arch(i, n, angle)) : null };
            });
            if (popAt?.key && !spots.some(s => s.key === popAt.key)) closePopup();
            redraw();
        },
        /** { home, sun: [lat, lon] or null, grid: bool, regions: decoded or null } */
        setOverlay(o) { overlay = { ...overlay, ...o }; redraw(); },
        flyTo,
        /** Turns to a spot and opens its popup, or its tooltip. */
        show(key) {
            const s = spots.find(q => q.key === key);
            if (!s) return;
            flyTo(s.ll[0], s.ll[1], Math.max(1, at.zoom));
            closePopup();
            const html = s.popup?.();
            if (html) openPopup(html, s.ll, key); else hover = key;
        },
        resize,
    };
}
