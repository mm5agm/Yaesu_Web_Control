// Settings page tabs, shared by YWC and IWC.
//
// Instead of one long page, the Settings sections are grouped under a row of
// tabs (Radio, Audio, Programs...), the way WSJT-X groups its Settings. The
// page says which group each part belongs to, so each app keeps its own grouping:
//
//   <nav id="settingsTabs" hidden data-default="overview">
//       <button type="button" class="settings-tab" data-show-tab="radio">
//           <i class="bi bi-broadcast"></i><span>Radio</span></button>
//       ...
//       <button type="button" class="settings-tab" data-show-tab="all">...</button>
//   </nav>
//   <details class="settings-section" data-tab="radio">...</details>
//
// data-tab can name more than one group ("overview network"). A part with no
// data-tab, such as the Save button, shows on every tab. The "all" tab shows
// the whole page as it was before tabs. A tab whose group has nothing on the
// page (Developer, for most people) is hidden.
//
// Hiding a tab only hides it from view: every setting stays in the form, so
// Save Settings saves the lot, as before. Without JavaScript the tabs stay
// hidden and the page is the old long one.
//
// The tab chosen is kept in this browser, and /Settings#tab-radio opens a tab
// directly. A search, a deep link to a setting, or a value that needs fixing
// before saving switches to the tab that holds it. Nothing here writes a
// setting or talks to the radio.
(function () {
    'use strict';

    const KEY = 'rwc.settings.tab';
    const ALL = 'all';
    const HASH = 'tab-';

    let bar = null;
    let buttons = [];
    let current = null;

    const groupsOf = el => (el.dataset.tab || '').split(/\s+/).filter(Boolean);
    const members = () => Array.from(document.querySelectorAll('[data-tab]'));
    const known = name => buttons.some(b => b.dataset.showTab === name && !b.hidden);

    function store(name) {
        try { localStorage.setItem(KEY, name); } catch { /* private mode */ }
    }

    function stored() {
        try { return localStorage.getItem(KEY); } catch { return null; }
    }

    // The group that holds an element, or null if it shows on every tab.
    function groupFor(el) {
        const host = el && el.closest ? el.closest('[data-tab]') : null;
        return host ? groupsOf(host)[0] || null : null;
    }

    function select(name, opts) {
        const o = opts || {};
        if (!known(name)) return false;
        const changed = name !== current;
        current = name;
        for (const el of members()) {
            el.classList.toggle('settings-tab-hidden', name !== ALL && !groupsOf(el).includes(name));
        }
        for (const b of buttons) {
            const on = b.dataset.showTab === name;
            b.classList.toggle('active', on);
            b.setAttribute('aria-selected', String(on));
            b.tabIndex = on ? 0 : -1;
        }
        // A tab's sections open when you choose it; that is the point of the tab.
        if (o.openSections && name !== ALL) {
            for (const el of members()) {
                if (!el.classList.contains('settings-tab-hidden') && el.matches('details.settings-section')) el.open = true;
            }
        }
        if (o.remember !== false) store(name);
        if (o.hash) history.replaceState(null, '', '#' + HASH + name);
        if (o.focus) {
            const b = buttons.find(x => x.dataset.showTab === name);
            if (b) b.focus();
        }
        // Spectrum previews and the search box measure themselves on resize.
        if (changed) window.dispatchEvent(new Event('resize'));
        return true;
    }

    // Switch to the tab holding el, unless it is already on view.
    function showFor(el) {
        if (!bar || current === ALL) return;
        const group = groupFor(el);
        if (!group) return;
        const host = el.closest('[data-tab]');
        if (host && groupsOf(host).includes(current)) return;
        select(group);
    }

    // Typing in the search box searches every tab; choosing a tab ends it.
    function clearSearch() {
        const input = document.getElementById('settingsSearchInput');
        if (input && input.value) {
            input.value = '';
            input.dispatchEvent(new Event('input'));
        }
    }

    function onClick(e) {
        const b = e.target.closest('button[data-show-tab]');
        if (!b) return;
        clearSearch();
        select(b.dataset.showTab, { openSections: true, hash: true });
    }

    function onKey(e) {
        const shown = buttons.filter(b => !b.hidden);
        const at = shown.indexOf(document.activeElement);
        if (at < 0) return;
        let next = -1;
        if (e.key === 'ArrowRight' || e.key === 'ArrowDown') next = (at + 1) % shown.length;
        else if (e.key === 'ArrowLeft' || e.key === 'ArrowUp') next = (at - 1 + shown.length) % shown.length;
        else if (e.key === 'Home') next = 0;
        else if (e.key === 'End') next = shown.length - 1;
        if (next < 0) return;
        e.preventDefault();
        clearSearch();
        select(shown[next].dataset.showTab, { openSections: true, hash: true, focus: true });
    }

    function fromHash() {
        const h = decodeURIComponent((location.hash || '').slice(1));
        if (!h) return null;
        if (h.indexOf(HASH) === 0) return known(h.slice(HASH.length)) ? h.slice(HASH.length) : null;
        // A link to a section by its id (#remoteAudioSection) or to a setting
        // (#detailed-logging, which the search also follows).
        const el = document.getElementById(h) || document.querySelector(`[data-setting="${CSS.escape(h)}"]`);
        return el ? groupFor(el) : null;
    }

    function onHash() {
        const name = fromHash();
        if (name && name !== current && current !== ALL) select(name, { openSections: true });
    }

    function firstServerError() {
        return document.querySelector('.input-validation-error, .field-validation-error:not(:empty)');
    }

    function addStyles() {
        const style = document.createElement('style');
        style.textContent = `
            .settings-tabs { display: flex; flex-wrap: wrap; align-items: flex-end; gap: .15rem; margin-bottom: 1rem;
                border-bottom: 1px solid var(--bs-border-color, #dee2e6); background: var(--bs-body-bg, #fff); }
            .settings-tabs[hidden] { display: none; }
            .settings-tab { display: inline-flex; align-items: center; gap: .4rem; margin-bottom: -1px; padding: .45rem .7rem;
                border: 1px solid transparent; border-bottom: 0; border-radius: .375rem .375rem 0 0; background: none;
                color: #0a58ca; font-weight: 500; line-height: 1.2; white-space: nowrap; }
            .settings-tab[hidden] { display: none; }
            .settings-tab i { font-size: 1rem; }
            .settings-tab:hover { background: var(--bs-tertiary-bg, #f1f3f5); border-color: var(--bs-border-color, #dee2e6); }
            .settings-tab:focus-visible { outline: 3px solid #0d6efd; outline-offset: -3px; }
            .settings-tab.active { background: var(--bs-body-bg, #fff); color: var(--bs-body-color, #212529); font-weight: 700;
                border-color: var(--bs-border-color, #dee2e6); box-shadow: inset 0 3px 0 #0d6efd; }
            html:not(.settings-searching) .settings-tab-hidden { display: none !important; }
            .settings-searching [data-tab]:not(details) { display: none !important; }
            .settings-searching .settings-tab.active { color: #0a58ca; font-weight: 500; box-shadow: none; }
        `;
        document.head.appendChild(style);
    }

    function init() {
        bar = document.getElementById('settingsTabs');
        if (!bar) return;
        addStyles();
        buttons = Array.from(bar.querySelectorAll('button[data-show-tab]'));
        bar.setAttribute('role', 'tablist');
        const groups = new Set(members().flatMap(groupsOf));
        for (const b of buttons) {
            b.type = 'button';
            b.setAttribute('role', 'tab');
            b.hidden = b.dataset.showTab !== ALL && !groups.has(b.dataset.showTab);
        }
        bar.addEventListener('click', onClick);
        bar.addEventListener('keydown', onKey);
        window.addEventListener('hashchange', onHash);

        // A value the browser won't accept, in a tab that's out of view: show
        // it, so the page's own handler (and the browser) can focus it.
        document.addEventListener('invalid', e => showFor(e.target), true);

        bar.hidden = false;
        // A page that sticks the tabs to the top puts its search box under them.
        const measure = () => document.documentElement.style.setProperty('--settings-tabs-h', bar.offsetHeight + 'px');
        measure();
        window.addEventListener('resize', measure);
        const error = firstServerError();
        const first = buttons.find(b => !b.hidden);
        const start = (error && groupFor(error))
            || fromHash()
            || stored()
            || bar.dataset.default
            || (first && first.dataset.showTab);
        if (!select(start, { remember: !error, openSections: !error })) {
            select(bar.dataset.default, { openSections: true }) || (first && select(first.dataset.showTab, { openSections: true }));
        }
    }

    window.SettingsTabs = {
        select: name => select(name, { openSections: true }),
        showFor,
        current: () => current,
    };

    if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', init);
    else init();
})();
