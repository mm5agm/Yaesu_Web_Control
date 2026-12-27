namespace RadioWebControl.Core.Services.Profiles
{
    /// <summary>The page itself. Nothing else is being served yet, so its style and script are in it.</summary>
    internal static class NewRadioHtml
    {
        public const string Text = """
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<link rel="icon" href="data:,">
<title>Set up a new radio - {{title}}</title>
<style>
:root { color-scheme: dark; }
body { margin: 0; background: #12161c; color: #e8edf3; font: 1.05rem/1.5 "Segoe UI", system-ui, sans-serif; }
main { max-width: 40rem; margin: 2rem auto; padding: 0 1rem; }
h1 { font-size: 1.6rem; margin: 0 0 .5rem; }
.card { background: #1c232d; border: 1px solid #3a4655; border-radius: .6rem; padding: 1rem 1.25rem; margin: 1rem 0; }
select { width: 100%; font: inherit; padding: .5rem; background: #12161c; color: inherit; border: 1px solid #6b7a8d; border-radius: .4rem; margin-top: .25rem; }
fieldset { border: 0; margin: 1rem 0 0; padding: 0; }
legend { padding: 0; font-weight: 600; }
.box { display: flex; gap: .7rem; padding: .4rem .2rem; cursor: pointer; }
.box input { width: 1.3rem; height: 1.3rem; margin: .15rem 0 0; flex: none; }
small { display: block; color: #b8c4d2; }
button { font: inherit; font-weight: 600; padding: .6rem 1.2rem; border-radius: .4rem; border: 1px solid #6b7a8d; background: #2a3441; color: inherit; cursor: pointer; margin: 0 .6rem .6rem 0; }
button.main { background: #1f7a43; border-color: #37a866; color: #fff; }
button:disabled { opacity: .5; cursor: default; }
:focus-visible { outline: 3px solid #6cb6ff; outline-offset: 2px; }
a { color: #8cc8ff; }
.bad { color: #ff9c9c; }
</style>
</head>
<body>
<main>
<h1>Set up a new radio: {{title}}</h1>
<p>This radio has no settings yet. You can copy some from a radio you have already set up, so there is less to fill in. The other radio's settings aren't changed.</p>
<form id="form">
<div class="card">
<label for="from">Copy from</label>
<select id="from">{{from}}</select>
<fieldset><legend>What to copy</legend>{{boxes}}</fieldset>
</div>
<div class="card">
<strong>Not copied, because they belong to one radio</strong>
<p>The radio's model, port and network address, sound devices, spectrum and meter settings, and CW and RTTY setup for that radio.</p>
<strong>Not copied, to be safe</strong>
<p>Passwords, access from other computers, voice keyer messages, and switching the high SWR stop off. It is on for a new radio.</p>
</div>
<button class="main" id="copy" type="submit">Copy and continue</button>
<button id="nothing" type="button">Start with nothing</button>
<p id="say" role="status" aria-live="polite">Next, the setup wizard asks for the radio and its port.</p>
</form>
</main>
<script>
const say = (text, bad) => { const p = document.getElementById('say'); p.textContent = text; p.className = bad ? 'bad' : ''; };
const buttons = document.querySelectorAll('button');
const wait = ms => new Promise(r => setTimeout(r, ms));
let done = false;

// Held open for as long as the page is: closing it without choosing closes the program.
(async () => {
    while (!done) {
        try { const r = await fetch('/open', { cache: 'no-store' }); await r.text(); } catch { }
        if (!done) await wait(1000);
    }
})();

async function choose(from) {
    buttons.forEach(b => b.disabled = true);
    say('Please wait…');
    const groups = [...document.querySelectorAll('input[name=group]:checked')].map(x => x.value);
    try {
        const r = await fetch('/choose', { method: 'POST', headers: { 'Content-Type': 'application/json', 'X-Token': '{{token}}' }, body: JSON.stringify({ from, groups }) });
        const answer = await r.json();
        if (!r.ok) throw new Error(answer.error);
        done = true;
        await follow(`http://localhost:${answer.port}/setup`);
    } catch (e) {
        done = false;
        buttons.forEach(b => b.disabled = false);
        say(e instanceof TypeError ? '{{app}} is not answering. Close this page and start it again.' : e.message, true);
    }
}

async function follow(address) {
    say('Starting {{app}}…');
    for (let i = 0; ; i++) {
        await wait(500);
        try { await fetch(address, { mode: 'no-cors', cache: 'no-store' }); location.replace(address); return; } catch { }
        if (i === 80) {
            say('It is taking longer than usual. When its icon shows by the clock, open ', true);
            const a = document.createElement('a');
            a.href = a.textContent = address;
            document.getElementById('say').append(a);
        }
    }
}

document.getElementById('form').addEventListener('submit', e => { e.preventDefault(); choose(Number(document.getElementById('from').value)); });
document.getElementById('nothing').addEventListener('click', () => choose(null));
</script>
</body>
</html>
""";
    }
}
