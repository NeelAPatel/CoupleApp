import { esc, icon } from './controls.js';
import { loadLibraries } from './fluent.js';

const names = ['Neel', 'Sam'];
const emojis = ['🐻','🦊','🐱','🐶','🐼','🐸','🐨','🐰','🐯','🦁','🐷','🐧','🦄','🐙','🌻'];
const initial = () => ({ mine: null, yours: null, remoteMine: null, remoteYours: null, nickname: 'Partner', view: 'main', notice: '', dirty: false, messages: [], draft: '', previous: 'settings' });
let state = [initial(), initial()];
const panels = [document.querySelector('#panel0'), document.querySelector('#panel1')];
const $ = id => document.querySelector('#' + id);
const partnerName = i => names[1-i];
const label = (i, own) => own ? names[i] : state[i].nickname;
function avatar(i, own) {
  const s = state[i];
  return own ? s.mine || s.remoteYours || '🐻' : s.remoteMine || s.yours || '🐻';
}
function caption(i, own) {
  const s = state[i];
  if (own) return s.mine ? 'Your choice' : s.remoteYours ? `${partnerName(i)}’s choice` : 'Default avatar';
  return s.remoteMine ? `${partnerName(i)}’s choice` : s.yours ? 'Your choice' : 'Default avatar';
}
function block(i) {
  return `<div class="columns ${$('layout').value === 'Stacked' ? 'stacked' : ''}">${[false,true].map(own => `<div class="person"><div class="avatar-wrap"><span class="avatar">${avatar(i,own)}</span><button class="pencil" data-action="pick-${own ? 'own' : 'partner'}" aria-label="Edit ${own ? 'your' : 'partner'} avatar">✎</button></div><div class="person-name">${esc(label(i,own))}${own ? ' (You)' : ''}</div>${own ? '' : '<button data-action="nickname">Edit nickname</button>'}<div class="caption">${esc(caption(i,own))}</div></div>`).join('')}</div>`;
}
function render(i) {
  const s = state[i]; let body = '';
  if (s.view === 'main') body = `<div class="chat-head"><span class="avatar" style="width:42px;height:42px;font-size:25px">${avatar(i,false)}</span><strong>${esc(s.nickname)}</strong><button data-action="settings" aria-label="Settings">${icon(i,'settings')}${s.notice ? '<span class="dot">●</span>' : ''}</button></div><div class="bubble">${esc(s.messages.at(-1) || 'Thinking of you ♥')}</div><form class="reply"><input name="message" aria-label="Message" placeholder="Write a reply" value="${esc(s.draft)}" required><button class="primary">Send</button></form>`;
  if (s.view === 'settings') body = `<header><h3>Settings</h3><button data-action="close">Done</button></header><h4>Partner</h4>${s.notice ? `<div class="notice">${esc(s.notice)}</div>` : ''}${block(i)}${s.dirty ? `<p class="hint">Changes reach ${partnerName(i)} with your next message</p>` : ''}<h4>Other settings</h4><div class="row-static">Notifications</div><div class="row-static">Appearance</div><div class="row-static">About</div>`;
  if (s.view === 'setup') body = `<header><h3>After pairing</h3></header><p>Make this feel like yours.</p>${block(i)}<label class="nickname">Nickname for ${partnerName(i)}<input data-nickname value="${esc(s.nickname)}"></label><div class="actions"><button data-action="skip">Skip</button><button class="primary" data-action="continue">Continue</button></div>`;
  if (s.view === 'picker') body = `<header><h3>Choose ${s.picking === 'own' ? 'your' : 'their'} avatar</h3><button data-action="back">Back</button></header>${s.picking === 'own' ? `<button class="pick-reset" data-action="use-pick">Use ${partnerName(i)}'s pick ${s.remoteYours || '🐻'}</button>` : ''}<div class="emoji-grid">${emojis.map(e => `<button data-emoji="${e}" aria-label="Choose ${e}">${e}</button>`).join('')}</div>`;
  panels[i].innerHTML = `<div class="card">${body}</div>`;
}
function renderAll() { state.forEach((_,i) => render(i)); }
function deliver(i, text) {
  const sender = state[i], recipient = state[1-i];
  if (sender.dirty) {
    if (recipient.remoteMine !== sender.mine) recipient.notice = sender.mine ? `${names[i]} chose their own avatar: ${sender.mine}` : `${names[i]} went back to your pick`;
    if (recipient.remoteYours !== sender.yours) recipient.notice = sender.yours ? `${names[i]} picked ${sender.yours} for you` : `${names[i]} cleared their pick for you`;
    recipient.remoteMine = sender.mine; recipient.remoteYours = sender.yours; sender.dirty = false;
  }
  recipient.messages.push(text); sender.draft = ''; renderAll();
}
panels.forEach((panel,i) => {
  panel.addEventListener('input', e => { if (e.target.matches('[data-nickname]')) state[i].nickname = e.target.value || 'Partner'; if (e.target.name === 'message') state[i].draft = e.target.value; });
  panel.addEventListener('submit', e => { e.preventDefault(); const text = new FormData(e.target).get('message').trim(); if (text) deliver(i,text); });
  panel.addEventListener('click', e => {
    const button = e.target.closest('button'); if (!button?.dataset.action && !button?.dataset.emoji) return; // re-rendering on Send would cancel the submit
    const s = state[i], action = button.dataset.action;
    if (button.dataset.emoji || action === 'use-pick') { const value = action === 'use-pick' ? null : button.dataset.emoji; const key = s.picking === 'own' ? 'mine' : 'yours'; if (s[key] !== value) { s[key] = value; s.dirty = true; } s.view = s.previous; }
    else if (action?.startsWith('pick-')) { s.previous = s.view; s.picking = action.slice(5); s.view = 'picker'; }
    else if (action === 'settings') s.view = 'settings';
    else if (action === 'close') { s.notice = ''; s.view = 'main'; }
    else if (action === 'back') s.view = s.previous;
    else if (action === 'continue' || action === 'skip') { if (action === 'skip') s.nickname = 'Partner'; s.view = 'main'; }
    else if (action === 'nickname') { const value = prompt('Nickname for ' + partnerName(i), s.nickname); if (value !== null) s.nickname = value.trim() || 'Partner'; }
    render(i);
  });
});
function theme() { document.body.classList.toggle('dark', $('theme').value === 'Dark' || ($('theme').value === 'System' && matchMedia('(prefers-color-scheme: dark)').matches)); }
$('theme').addEventListener('change',theme); matchMedia('(prefers-color-scheme: dark)').addEventListener('change',theme);
$('layout').addEventListener('change',renderAll);
$('winpencil').addEventListener('change', e => panels[1].classList.toggle('beside', e.target.value === 'Beside'));
$('long').addEventListener('change', e => { state.forEach((s,i) => s.nickname = e.target.checked ? `${partnerName(i)} my favorite person in the whole wide world` : 'Partner'); renderAll(); });
$('setup').addEventListener('click', () => { state.forEach(s => s.view = 'setup'); renderAll(); });
$('reset').addEventListener('click', () => { state = [initial(), initial()]; $('long').checked = false; renderAll(); });
theme(); renderAll(); loadLibraries(() => {}, panels[1]);
