import { esc } from './controls.js';
import { loadLibraries } from './fluent.js';
import { avatarResults, confirmation, counter, panel } from './views.js';
import { chrome, contextMenu, notification } from './desktop.js';

const setupStates = ['First run','Create code','Waiting for partner','Enter code','Wrong code',
  'Connecting','Compare emoji','Waiting for confirmation','Mismatch'];
const states = [...setupStates,'Name your partner','Paired main','Empty','Long message',
  'Emoji-only message','Composing','Sending','Sent','Held offline','Server offline','Update needed',
  'Settings','Avatar picker','Unlink confirm','Partner unlinked'];
const $ = selector => document.querySelector(selector);
const desktops = [...document.querySelectorAll('.desktop')];
const systemTheme = matchMedia('(prefers-color-scheme: dark)');
const storageKey = i => 'little-hearts.ui-v2.profile.' + i;
const defaultProfile = { name: 'Partner', avatar: '🐻' };
const cleanName = value => String(value).slice(0, 24).trim() || 'Partner';

function localProfile(i) {
  try {
    const saved = JSON.parse(localStorage.getItem(storageKey(i)));
    if (saved && typeof saved.name === 'string' && typeof saved.avatar === 'string') {
      return { name: cleanName(saved.name), avatar: saved.avatar.slice(0, 12) };
    }
  } catch { /* Storage can be unavailable in private contexts. */ }
  return { ...defaultProfile };
}

function fresh(i, online = true) {
  return {
    ...localProfile(i), view: 'First run', open: true, message: '', draft: '', online,
    badge: false, notification: false, confirmed: false, category: 'All', search: '',
    recents: ['🐻','🐱'], digits: Array(6).fill(''), operation: 0, notice: 0, receipt: 0,
    settings: { notifications: true, hide: false, sound: true, quiet: false, login: true, auto: 'Never' },
  };
}

let sides = [fresh(0), fresh(1)];
let paired = false;
let server = true;
let held = [null, null];
let theme = 'System';
let code = 'LOVE42';
let expires = Date.now() + 600000;
let dark = systemTheme.matches;

function newCode() {
  code = Math.floor(Math.random() * 36 ** 6).toString(36).padStart(6, '0').toUpperCase();
  expires = Date.now() + 600000;
}

function tick() {
  const remaining = Math.max(0, Math.ceil((expires - Date.now()) / 1000));
  if (!remaining) {
    newCode();
    render();
    return;
  }
  const text = Math.floor(remaining / 60) + ':' + String(remaining % 60).padStart(2, '0');
  document.querySelectorAll('.timer').forEach(el => { el.textContent = text; });
}

function setMarkup(el, markup) {
  if (el.renderedMarkup === markup) return;
  el.innerHTML = markup;
  el.renderedMarkup = markup;
}

desktops.forEach(d => {
  d.innerHTML = '<div class="chrome"></div><div class="panel-frame"><div class="panel"></div></div>' +
    '<div class="modal-layer" hidden></div><div class="context" hidden></div><div class="notification" hidden></div>';
});

function render() {
  dark = theme === 'Dark' || (theme === 'System' && systemTheme.matches);
  document.body.classList.toggle('dark', dark);
  $('#theme').value = theme;
  $('#server').checked = server;
  sides.forEach((s, i) => {
    const d = desktops[i];
    const frame = d.querySelector('.panel-frame');
    const modal = d.querySelector('.modal-layer');
    const notice = d.querySelector('.notification');
    frame.hidden = !s.open;
    frame.inert = s.view === 'Unlink confirm';
    notice.hidden = !s.notification;
    modal.hidden = !s.open || s.view !== 'Unlink confirm' || s.notification;
    $('#online' + i).checked = s.online;
    setMarkup(d.querySelector('.chrome'), chrome(i, s, dark));
    setMarkup(frame.querySelector('.panel'), panel(i, s, { paired, server, other: sides[1-i], theme, code, dark }));
    setMarkup(notice, s.notification ? notification(i, s, dark) : '');
    setMarkup(modal, modal.hidden ? '' : confirmation(i, dark));
    const fluentDialog = modal.querySelector('fluent-dialog');
    if (fluentDialog && !fluentDialog.openScheduled) {
      fluentDialog.openScheduled = true;
      requestAnimationFrame(() => {
        const dialog = fluentDialog.shadowRoot?.querySelector('dialog');
        if (!fluentDialog.isConnected || !dialog || dialog.open) return;
        dialog.show();
        dialog.addEventListener('cancel', event => {
          event.preventDefault();
          act(i, 'settings');
        });
        fluentDialog.querySelector('[data-action="settings"]')?.focus();
      });
    }
  });
  tick();
}

function clearMessage(s) {
  s.message = '';
  s.badge = false;
  s.notification = false;
  s.receipt++;
}

function later(i, s, delay, callback) {
  setTimeout(() => {
    if (sides[i] === s) callback();
  }, delay);
}

function deliver(i, message) {
  const s = sides[i];
  s.message = message;
  s.badge = true;
  s.notification = s.settings.notifications && !s.settings.quiet;
  const receipt = ++s.receipt;
  const notice = ++s.notice;
  later(i, s, 5000, () => {
    if (s.notice === notice && s.notification) {
      s.notification = false;
      render();
    }
  });
  later(i, s, 24 * 3600000, () => {
    if (s.receipt === receipt) {
      s.badge = false;
      render();
    }
  });
  if (s.settings.auto !== 'Never') {
    later(i, s, parseInt(s.settings.auto, 10) * 3600000, () => {
      if (s.receipt === receipt) {
        clearMessage(s);
        render();
      }
    });
  }
  const d = desktops[i];
  d.classList.add('arrived');
  clearTimeout(d.animationTimer);
  d.animationTimer = setTimeout(() => d.classList.remove('arrived'), 650);
}

function flushHeld() {
  if (!paired || !server) return;
  sides.forEach((s, i) => {
    if (!s.online || held[i] === null) return;
    deliver(i, held[i]);
    held[i] = null;
  });
}

function startProfile(s, view) {
  s.profileDraft = { name: s.name === 'Partner' ? '' : s.name, avatar: s.avatar };
  s.view = view;
}

function saveProfile(i, s) {
  const profile = { name: cleanName(s.profileDraft.name), avatar: s.profileDraft.avatar };
  Object.assign(s, profile);
  try { localStorage.setItem(storageKey(i), JSON.stringify(profile)); } catch { /* Keep the session value. */ }
}

function jump(view) {
  paired = ![...setupStates, 'Partner unlinked'].includes(view);
  server = view !== 'Server offline';
  held = [null, null];
  sides = sides.map((previous, i) => ({
    ...fresh(i, view !== 'Held offline' || i === 0),
    settings: previous.settings, view,
  }));
  sides.forEach(s => {
    if (view === 'Name your partner') startProfile(s, view);
    if (view === 'Avatar picker') s.avatarReturn = 'Settings';
    if (view === 'Connecting') s.digits = [...code];
    if (view === 'Sending') s.draft = 'Thinking of you';
  });
  if (view === 'Waiting for confirmation') {
    sides[0].confirmed = true;
    sides[1].view = 'Compare emoji';
  }
  const s = sides[0];
  if (view === 'Long message') s.message = 'Thinking of you. '.repeat(9).slice(0,150);
  if (view === 'Emoji-only message') s.message = '🥰 💕 🌻';
  if (view === 'Paired main') s.message = 'Thinking of you ♡';
  if (view === 'Composing') s.draft = 'Thinking of you';
  closeMenus();
  render();
}

function closeMenus() {
  desktops.forEach(d => { d.querySelector('.context').hidden = true; });
}

function showMenu(i) {
  const menu = desktops[i].querySelector('.context');
  const open = menu.hidden;
  closeMenus();
  if (!open) return;
  menu.innerHTML = contextMenu(i, dark);
  menu.hidden = false;
  menu.querySelector('fluent-menu-item, glass-menu-item, [data-action]')?.focus();
}

function focusField(i, key) {
  const field = desktops[i].querySelector('[data-field="' + key + '"]');
  const input = field?.shadowRoot?.querySelector('input,textarea') || field;
  input?.focus();
}

function goBack(s) {
  if (s.view === 'Avatar picker') s.view = s.avatarReturn;
  else if (s.view === 'Edit partner' || s.view === 'Unlink confirm') s.view = 'Settings';
  else s.view = paired ? 'Paired main' : 'First run';
}

function connect(i, s, other) {
  if (s.view === 'Connecting') return;
  if (s.digits.join('') !== code) {
    s.view = 'Wrong code';
    s.digits = Array(6).fill('');
    render();
    focusField(i, 'digit0');
    return;
  }
  s.view = 'Connecting';
  render();
  later(i, s, 650, () => {
    if (s.view !== 'Connecting') return;
    s.confirmed = other.confirmed = false;
    s.view = other.view = 'Compare emoji';
    other.open = true;
    render();
  });
}

function send(i, s, other) {
  const message = s.draft.trim();
  if (!message || !paired || ['Sending','Update needed'].includes(s.view)) return;
  s.view = 'Sending';
  const operation = ++s.operation;
  render();
  later(i, s, 600, () => {
    if (!paired || operation !== s.operation) return;
    s.draft = '';
    const queued = !server || !other.online;
    if (queued) held[1-i] = message;
    else deliver(1-i, message);
    const status = queued ? 'Held offline' : 'Sent';
    if (s.view === 'Sending') s.view = status;
    render();
    later(i, s, 2200, () => {
      if (operation === s.operation && s.view === status) {
        s.view = 'Paired main';
        render();
      }
    });
  });
}

async function act(i, action, control) {
  const s = sides[i];
  const other = sides[1-i];
  closeMenus();
  if (action.startsWith('emoji:')) {
    const avatar = action.slice(6);
    s.recents = [avatar, ...s.recents.filter(item => item !== avatar)].slice(0, 8);
    s.view = s.avatarReturn;
    if (s.view === 'Settings') {
      s.profileDraft = { name: s.name, avatar };
      saveProfile(i, s);
    } else s.profileDraft.avatar = avatar;
    render();
    return;
  }
  switch (action) {
    case 'tray': s.open = !s.open; s.notification = false; break;
    case 'open':
    case 'read': s.open = true; s.notification = false; break;
    case 'dismiss': s.notification = false; break;
    case 'quit': s.open = false; break;
    case 'settings': s.open = true; s.view = 'Settings'; break;
    case 'back': goBack(s); break;
    case 'first': s.view = 'First run'; break;
    case 'create': newCode(); s.view = 'Create code'; break;
    case 'newcode': newCode(); break;
    case 'copy':
      try {
        await navigator.clipboard.writeText(code);
        control.textContent = 'Copied';
      } catch { control.textContent = 'Copy unavailable'; }
      return;
    case 'enter':
      s.view = 'Enter code';
      s.digits = Array(6).fill('');
      render();
      focusField(i, 'digit0');
      return;
    case 'connect': connect(i, s, other); return;
    case 'match':
      s.confirmed = true;
      if (other.confirmed) {
        paired = true;
        startProfile(s, 'Name your partner');
        startProfile(other, 'Name your partner');
        s.open = other.open = true;
      } else s.view = 'Waiting for confirmation';
      break;
    case 'mismatch':
      s.view = other.view = 'Mismatch';
      s.confirmed = other.confirmed = false;
      break;
    case 'edit-profile': startProfile(s, 'Edit partner'); break;
    case 'avatar':
      s.avatarReturn = s.view;
      s.search = '';
      s.category = 'All';
      s.view = 'Avatar picker';
      break;
    case 'save-profile':
    case 'skip-profile':
      if (action === 'save-profile') saveProfile(i, s);
      s.view = s.view === 'Edit partner' ? 'Settings' : 'Paired main';
      break;
    case 'clear': clearMessage(s); break;
    case 'send': send(i, s, other); return;
    case 'unlink':
      s.view = 'Unlink confirm';
      render();
      desktops[i].querySelector('.modal-layer [data-action="settings"]')?.focus();
      return;
    case 'confirm-unlink':
      paired = false;
      held = [null, null];
      sides.forEach((device, index) => {
        sides[index] = { ...fresh(index, device.online), settings: device.settings, open: device.open };
      });
      sides[1-i].view = 'Partner unlinked';
      break;
    case 'log': control.textContent = 'Ready'; return;
    default: return;
  }
  render();
}

$('#jump').innerHTML = states.map(value => '<option>' + esc(value) + '</option>').join('');
$('#jump').onchange = event => jump(event.target.value);
$('#theme').onchange = event => { theme = event.target.value; render(); };
$('#server').onchange = event => { server = event.target.checked; flushHeld(); render(); };
sides.forEach((_, i) => {
  $('#online' + i).onchange = event => { sides[i].online = event.target.checked; flushHeld(); render(); };
});
$('#receive').onclick = () => { deliver(0, 'Thinking of you ♡'); render(); };
$('#reset').onclick = () => {
  sides.forEach((_, i) => {
    try { localStorage.removeItem(storageKey(i)); } catch { /* Storage can be unavailable. */ }
  });
  newCode();
  $('#jump').value = 'First run';
  jump('First run');
};

desktops.forEach((d, i) => {
  d.addEventListener('click', event => {
    const control = event.target.closest('[data-action]');
    if (control && !control.hasAttribute('disabled')) act(i, control.dataset.action, control);
    else if (event.target === d) {
      sides[i].open = false;
      closeMenus();
      render();
    }
  });

  d.addEventListener('contextmenu', event => {
    if (!event.target.closest('.tray')) return;
    event.preventDefault();
    showMenu(i);
  });

  d.addEventListener('select', event => {
    if (event.target.matches('glass-menu') && event.detail?.value) act(i, event.detail.value);
  });

  d.addEventListener('input', event => {
    const el = event.target;
    const key = el.dataset.field;
    if (!key) return;
    const s = sides[i];
    const value = el.value ?? '';
    if (key === 'reply') {
      s.draft = value.slice(0, 150);
      d.querySelector('.counter').textContent = counter(s.draft);
    } else if (key === 'name') {
      s.profileDraft.name = value.slice(0, 24);
    } else if (key === 'search') {
      s.search = value;
      d.querySelector('.avatar-results').innerHTML = avatarResults(i, s, dark);
    } else if (key.startsWith('digit')) {
      const n = Number(key.slice(5));
      s.digits[n] = value.toUpperCase().replace(/[^A-Z0-9]/g, '').slice(0, 1);
      if (el.value !== s.digits[n]) el.value = s.digits[n];
      if (s.digits[n] && n < 5) focusField(i, 'digit' + (n+1));
    }
  });

  d.addEventListener('paste', event => {
    if (!event.target.dataset.field?.startsWith('digit')) return;
    event.preventDefault();
    const chars = event.clipboardData.getData('text').toUpperCase().replace(/[^A-Z0-9]/g, '').slice(0, 6);
    const s = sides[i];
    s.digits = Array.from({ length: 6 }, (_, n) => chars[n] || '');
    d.querySelectorAll('[data-field^="digit"]').forEach((field, n) => { field.value = s.digits[n]; });
    focusField(i, 'digit' + Math.min(chars.length, 5));
  });

  d.addEventListener('change', event => {
    const el = event.target.closest('[data-setting]');
    if (!el) return;
    const key = el.dataset.setting;
    const value = event.detail?.value ?? el.value;
    const s = sides[i];
    if (key === 'theme') theme = value;
    else if (key === 'category') s.category = value;
    else if (key === 'auto') s.settings.auto = value;
    else s.settings[key] = event.detail?.checked ?? el.checked;
    if (!s.settings.notifications || s.settings.quiet) s.notification = false;
    render();
  });

  d.addEventListener('keydown', event => {
    const key = event.target.dataset.field;
    if (event.key === 'Escape') {
      closeMenus();
      if (sides[i].view === 'Unlink confirm') act(i, 'settings');
    }
    if (event.target.closest('.tray') && (event.key === 'ContextMenu' || event.shiftKey && event.key === 'F10')) {
      event.preventDefault();
      showMenu(i);
    }
    if (event.key !== 'Enter' || event.shiftKey || event.isComposing || !key) return;
    event.preventDefault();
    if (key === 'reply') act(i, 'send');
    if (key === 'name') act(i, 'save-profile');
    if (key.startsWith('digit')) act(i, 'connect');
  });
});

document.addEventListener('click', event => {
  if (!event.target.closest('.context, .tray')) closeMenus();
});
document.addEventListener('load', event => {
  if (event.target.matches?.('.glyph img')) event.target.parentElement.classList.add('loaded');
}, true);
systemTheme.addEventListener('change', render);
setInterval(tick, 1000);
render();
loadLibraries(render, desktops[1]);
