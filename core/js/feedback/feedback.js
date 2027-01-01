// "Tell us how it's going": a page that gets a GitHub Discussions post ready,
// with the version, the radio and the computer already in it. Shared by Icom Web
// Control and Yaesu Web Control.
//
// Nothing leaves this computer until the operator presses Start discussion on
// GitHub: this only builds a web address and opens it.

/** GitHub turns away an address much over 8,000 characters. */
export const MAX_URL = 7500;

const clean = v => String(v ?? '').replace(/\s+/g, ' ').trim();

/**
 * @param {{ kind: 'works'|'problem', text?: string, appName: string, version: string, radio?: string, system?: string }} f
 * @returns {{ title: string, body: string }}
 */
export function feedbackPost({ kind, text, appName, version, radio, system }) {
  const words = String(text ?? '').trim();
  const rig = clean(radio);
  const title = `${kind === 'problem' ? 'Problem' : 'It works'}: ${rig ? rig + ', ' : ''}${clean(version)}`;
  const ask = kind === 'problem'
    ? '(What did you do, what did you expect, and what happened instead?)'
    : '(What have you tried, and is there anything you would like to be different?)';
  const facts = [`${clean(appName)} ${clean(version)}`, rig && `Radio: ${rig}`, clean(system) && `Computer: ${clean(system)}`];
  return { title, body: `${words || ask}\n\n${facts.filter(Boolean).map(l => `- ${l}`).join('\n')}\n` };
}

/** The address of GitHub's new-discussion page with the post filled in, or null when it is too long for one. */
export function discussionUrl(repo, category, { title, body }) {
  const url = `https://github.com/${repo}/discussions/new?category=${encodeURIComponent(category)}`
    + `&title=${encodeURIComponent(title)}&body=${encodeURIComponent(body)}`;
  return url.length <= MAX_URL ? url : null;
}

/** Wires up Pages/Feedback.cshtml. */
export function startFeedback(root, { open = u => window.open(u, '_blank', 'noopener'), clipboard = navigator.clipboard } = {}) {
  const $ = id => root.querySelector('#' + id);
  const d = root.dataset;
  const say = msg => { $('feedbackStatus').textContent = msg; };
  const kind = () => $('feedbackProblem').checked ? 'problem' : 'works';
  const post = () => feedbackPost({
    kind: kind(), text: $('feedbackText').value,
    appName: d.appName, version: d.version, radio: d.radio, system: d.system
  });

  function show() {
    const p = post();
    $('feedbackPreview').textContent = `${p.title}\n\n${p.body}`;
    $('feedbackLog').hidden = kind() !== 'problem';
    say('');
  }

  $('feedbackOpen').addEventListener('click', () => {
    const url = discussionUrl(d.repo, kind() === 'problem' ? d.problemCategory : d.worksCategory, post());
    if (!url) { say('That is too long for GitHub to take this way. Press Copy the text, then paste it into a new discussion.'); return; }
    open(url);
    say('GitHub has opened in a new tab. Nothing is posted until you press Start discussion there.');
  });
  $('feedbackCopy').addEventListener('click', async () => {
    const p = post();
    try {
      await clipboard.writeText(`${p.title}\n\n${p.body}`);
      say('Copied.');
    } catch {
      // No clipboard on a plain http:// page from another computer.
      const sel = window.getSelection();
      sel.selectAllChildren($('feedbackPreview'));
      say('The browser would not copy it. The text above is selected: press Ctrl+C.');
    }
  });
  root.addEventListener('input', show);
  root.addEventListener('change', show);
  show();
}
