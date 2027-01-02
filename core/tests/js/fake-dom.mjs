// A very small stand-in for the browser DOM, enough for the panel tests that
// build elements, find them by id and click buttons. Not a test file itself
// (the runner only picks up *.test.mjs).

export class FakeElement {
    constructor(tag, doc) {
        this.tagName = String(tag).toUpperCase();
        this.ownerDocument = doc;
        this.children = [];
        this.parent = null;
        this.style = { setProperty(k, v) { this[k] = v; } };
        this.dataset = {};
        this.attributes = {};
        this.listeners = {};
        this.className = '';
        this.value = '';
        this.disabled = false;
        this.open = false;
        this.type = '';
        this.href = '';
        this.id = '';
        this._text = '';
        this._html = '';
    }

    get classList() {
        const has = c => this.className.split(' ').includes(c);
        return {
            contains: has,
            add: (...cs) => { for (const c of cs) if (!has(c)) this.className = (this.className + ' ' + c).trim(); },
            toggle: (c, on = !has(c)) => { this.className = this.className.split(' ').filter(x => x && x !== c).concat(on ? [c] : []).join(' '); return on; },
            remove: (...cs) => { this.className = this.className.split(' ').filter(c => !cs.includes(c)).join(' '); },
        };
    }

    get textContent() {
        return this._text + this.children.map(c => (typeof c === 'string' ? c : c.textContent)).join('');
    }
    set textContent(v) { this._text = String(v ?? ''); this.children = []; }

    get innerHTML() { return this._html; }
    set innerHTML(v) { this._html = String(v ?? ''); this._text = ''; this.children = []; }

    setAttribute(k, v) { this.attributes[k] = String(v); }
    getAttribute(k) { return this.attributes[k] ?? null; }

    append(...items) {
        for (const it of items) {
            if (typeof it === 'string') { this.children.push(it); continue; }
            it.remove();          // an element has one place: appending moves it
            it.parent = this;
            this.children.push(it);
        }
    }
    appendChild(el) { this.append(el); return el; }
    prepend(el) { el.parent = this; this.children.unshift(el); }
    remove() {
        if (this.parent) this.parent.children = this.parent.children.filter(c => c !== this);
        this.parent = null;
    }

    *walk() {
        for (const c of this.children) {
            if (typeof c === 'string') continue;
            yield c;
            yield* c.walk();
        }
    }
    findById(id) { for (const e of this.walk()) if (e.id === id) return e; return null; }
    querySelector() { return null; }
    querySelectorAll() { return []; }

    addEventListener(type, fn) { (this.listeners[type] ??= []).push(fn); }
    removeEventListener(type, fn) { this.listeners[type] = (this.listeners[type] ?? []).filter(f => f !== fn); }
    dispatch(type, ev = {}) { for (const fn of this.listeners[type] ?? []) fn({ type, target: this, preventDefault() {}, ...ev }); }
    click() { if (!this.disabled) this.dispatch('click'); }

    show() { this.open = true; }
    showModal() { this.open = true; }
    close() { this.open = false; }
    getBoundingClientRect() { return { left: 0, top: 0, width: 300, height: 200 }; }
}

export class FakeDocument {
    constructor() {
        this.body = new FakeElement('body', this);
        this.listeners = {};
        this.hidden = false;
        this.currentScript = null;
        this.events = [];
    }
    createTextNode(text) { return String(text); }
    createElement(tag) { return new FakeElement(tag, this); }
    getElementById(id) { return this.body.findById(id); }
    querySelector(sel) {
        // Tag names only, which is all the code under test asks for.
        for (const e of this.body.walk()) if (e.tagName === String(sel).toUpperCase()) return e;
        return null;
    }
    querySelectorAll() { return []; }
    addEventListener(type, fn) { (this.listeners[type] ??= []).push(fn); }
    removeEventListener() {}
    dispatchEvent(ev) { this.events.push(ev); return true; }

    /** Add an element with an id under body and return it. */
    add(tag, id) {
        const e = this.createElement(tag);
        e.id = id;
        this.body.append(e);
        return e;
    }
}

/** A fetch stub: routes maps a URL to a response spec or a function. */
export function fakeFetch(routes, calls = []) {
    return async (url, opts = {}) => {
        calls.push({ url, method: opts.method ?? 'GET' });
        let spec = routes[url];
        if (typeof spec === 'function') spec = await spec(opts);
        if (spec === undefined) throw new TypeError(`no route for ${url}`);
        if (spec instanceof Error) throw spec;
        const { status = 200, body } = spec;
        return {
            ok: status >= 200 && status < 300,
            status,
            statusText: `HTTP ${status}`,
            json: async () => {
                if (typeof body === 'string') return JSON.parse(body);
                return body;
            }
        };
    };
}

/** Let pending promise callbacks and zero-delay timers run. */
export async function settle(rounds = 5) {
    for (let i = 0; i < rounds; i++) await new Promise(r => setTimeout(r, 0));
}
