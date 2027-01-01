import { test } from 'node:test';
import assert from 'node:assert/strict';
import { discussionUrl, feedbackPost, startFeedback } from '../../js/feedback/feedback.js';

const facts = { appName: 'Icom Web Control', version: 'v1.7.2-pre36', radio: 'IC-7300MK2', system: 'Windows 11' };

test('the post says what it is, and carries the version, radio and computer', () => {
  const p = feedbackPost({ kind: 'works', text: '  All good on 40 m & 20 m.\n', ...facts });
  assert.equal(p.title, 'It works: IC-7300MK2, v1.7.2-pre36');
  assert.equal(p.body, 'All good on 40 m & 20 m.\n\n- Icom Web Control v1.7.2-pre36\n- Radio: IC-7300MK2\n- Computer: Windows 11\n');
  assert.match(feedbackPost({ kind: 'problem', ...facts }).title, /^Problem: /);
});

test('with nothing typed it asks, and a missing radio leaves no empty line', () => {
  const p = feedbackPost({ kind: 'problem', ...facts, radio: '' });
  assert.match(p.body, /^\(What did you do/);
  assert.equal(p.title, 'Problem: v1.7.2-pre36');
  assert.doesNotMatch(p.body, /Radio:/);
});

test('the address keeps every character, and is refused when GitHub would', () => {
  const p = feedbackPost({ kind: 'works', text: 'S9+20 & 50% #1?', ...facts });
  const u = new URL(discussionUrl('mm5agm/Icom_Web_Control', 'general', p));
  assert.equal(u.origin + u.pathname, 'https://github.com/mm5agm/Icom_Web_Control/discussions/new');
  assert.equal(u.searchParams.get('category'), 'general');
  assert.equal(u.searchParams.get('title'), p.title);
  assert.equal(u.searchParams.get('body'), p.body);
  assert.equal(discussionUrl('a/b', 'general', { title: 't', body: 'é'.repeat(2000) }), null);
});

function page(problem = false) {
  const els = {};
  const el = id => els[id] ??= { id, value: '', checked: false, hidden: false, textContent: '', on: {}, addEventListener(t, f) { this.on[t] = f; } };
  el('feedbackProblem').checked = problem;
  const root = {
    dataset: { ...facts, repo: 'mm5agm/Icom_Web_Control', worksCategory: 'general', problemCategory: 'q-a' },
    on: {}, addEventListener(t, f) { this.on[t] = f; }, querySelector: s => el(s.slice(1))
  };
  return { root, el };
}

test('nothing is opened until the button is pressed, and each kind goes to its own place', () => {
  const { root, el } = page();
  const opened = [];
  startFeedback(root, { open: u => opened.push(u), clipboard: {} });
  assert.match(el('feedbackPreview').textContent, /^It works: IC-7300MK2/);
  assert.equal(el('feedbackLog').hidden, true);
  assert.deepEqual(opened, []);

  el('feedbackProblem').checked = true;
  root.on.change();
  assert.equal(el('feedbackLog').hidden, false);
  el('feedbackOpen').on.click();
  assert.equal(opened.length, 1);
  assert.match(opened[0], /category=q-a&title=Problem/);
  assert.match(el('feedbackStatus').textContent, /Nothing is posted until/);
});

test('Copy the text copies what is shown', async () => {
  const { root, el } = page();
  let copied = '';
  startFeedback(root, { open() {}, clipboard: { writeText: async t => { copied = t; } } });
  await el('feedbackCopy').on.click();
  assert.equal(copied, el('feedbackPreview').textContent);
});
