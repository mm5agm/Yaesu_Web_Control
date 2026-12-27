// A Show button beside every password box in Settings, so you can check what you typed.
(function () {
    'use strict';
    document.querySelectorAll('input[type="password"]').forEach(input => {
        const name = (document.querySelector(`label[for="${input.id}"]`)?.firstChild?.textContent || 'password').trim();
        const row = document.createElement('div');
        row.className = 'd-flex gap-2 align-items-start';
        const button = document.createElement('button');
        button.type = 'button';
        button.className = 'btn btn-outline-secondary';
        button.id = input.id + 'Show';
        const show = on => {
            input.type = on ? 'text' : 'password';
            button.textContent = on ? 'Hide' : 'Show';
            button.setAttribute('aria-label', `${button.textContent} ${name}`);
        };
        input.spellcheck = false;
        input.setAttribute('autocapitalize', 'off');
        input.replaceWith(row);
        row.append(input, button);
        show(false);
        button.addEventListener('click', () => show(input.type === 'password'));
        // Hidden again before it is sent, so the browser doesn't offer it as ordinary text later.
        input.form?.addEventListener('submit', () => show(false));
    });
})();
