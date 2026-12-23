import { controls, esc, has } from './controls.js';

const categories = {
  Animals: ['🐻','🐱','🐰','🐼','🦊','🐸','🐝','🐶'],
  Nature: ['🌷','🌻','🌙','⭐','🌈','🍀'],
  Faces: ['😊','🥰','😎','😍','🤗','😺'],
  Hearts: ['❤️','💖','💜','💛','💚','🩷'],
};

export function avatarResults(side, s, dark) {
  const { button } = controls(side, dark);
  const results = Object.entries(categories)
    .filter(([group]) => s.category === 'All' || group === s.category)
    .flatMap(([group, emoji]) => emoji.filter(item => (group + ' ' + item).toLowerCase().includes(s.search.trim().toLowerCase())));
  const grid = items => '<div class="emoji-grid">' + items.map(item => button(item, 'emoji:' + item)).join('') + '</div>';
  return (s.search ? '' : '<h3>Recent</h3>' + grid(s.recents)) +
    '<h3>Emoji</h3>' + (results.length ? grid(results) : '<p class="muted">No matching emoji.</p>');
}

export function panel(side, s, { paired, server, other, theme, code, dark }) {
  const { button, field, toggle, select, icon } = controls(side, dark);
  const title = text => '<div class="heading subheading">' +
    button(icon('back'), 'back', 'icon', 'aria-label="Back"') + '<h2>' + text + '</h2></div>';
  const tools = button(icon('settings'), 'settings', 'icon', 'aria-label="Settings"');
  const group = content => '<div class="group">' + content + '</div>';
  const actions = (...items) => '<div class="actions">' + items.join('') + '</div>';
  const info = (text, tone = '') => '<div class="info ' + tone + '" role="status">' + icon('info') + '<span>' + text + '</span></div>';
  const row = (label, glyph, control) => '<div class="row"><span class="row-label">' +
    (side ? icon(glyph) : '') + label + '</span>' + control + '</div>';
  const switchRow = (label, glyph, key) => row(label, glyph, toggle(key, label, s.settings[key]));

  switch (s.view) {
    case 'First run':
    case 'Partner unlinked':
      return '<div class="heading"><h2>Little Hearts</h2>' + tools + '</div><div class="onboarding">' +
        '<div class="app-mark">' + icon('heart') + '</div>' +
        (s.view === 'Partner unlinked' ? '<h3>Partner unlinked</h3><p>Pair again to send messages.</p>'
          : '<h3>Stay close</h3><p>Connect with your partner to get started.</p>') +
        actions(button('Create code', 'create', 'primary'), button('Enter code', 'enter')) + '</div>';
    case 'Create code':
    case 'Waiting for partner':
      return title('Your code') + '<div class="onboarding"><p>Share this code with your partner.</p>' +
        '<div class="code">' + code.slice(0,3) + ' ' + code.slice(3) + '</div>' +
        '<p>Expires in <span class="timer"></span></p><p role="status">Waiting for partner…</p>' +
        actions(button('Copy', 'copy', 'primary'), button('New code', 'newcode'), button('Cancel', 'first')) + '</div>';
    case 'Enter code':
    case 'Wrong code':
    case 'Connecting': {
      const busy = s.view === 'Connecting';
      return title('Enter code') + '<div class="onboarding"><p>Enter your partner’s six-character code.</p>' +
        '<div class="boxes">' + s.digits.map((char, i) => field('digit' + i, 'Code character ' + (i+1),
          char, 'maxlength="1" autocomplete="off" ' + (busy ? 'disabled' : ''))).join('') + '</div>' +
        (s.view === 'Wrong code' ? info('That code doesn’t match. Try again.', 'warning') : '') +
        actions(button(busy ? 'Connecting…' : 'Connect', 'connect', 'primary', busy ? 'disabled' : '')) + '</div>';
    }
    case 'Compare emoji':
    case 'Waiting for confirmation':
    case 'Mismatch': {
      const waiting = s.view === 'Waiting for confirmation';
      const mismatch = s.view === 'Mismatch';
      return title('Compare emoji') + '<div class="onboarding"><p>' +
        (mismatch ? 'The emoji didn’t match. Please pair again.' : waiting ? 'Waiting for your partner to confirm…'
          : 'Do these match on both devices?') + '</p><div class="compare">🐻 🌷 🐝 🌙</div>' +
        (mismatch ? actions(button('Start again', 'first', 'primary'))
          : actions(button('They match', 'match', 'primary', waiting ? 'disabled' : ''),
            button('They don’t match', 'mismatch'))) + '</div>';
    }
    case 'Name your partner':
    case 'Edit partner': {
      const editing = s.view === 'Edit partner';
      return (editing ? title('Edit partner') : '<div class="heading"><h2>Name your partner</h2></div>') +
        '<div class="onboarding profile"><div class="avatar">' + esc(s.profileDraft.avatar) + '</div>' +
        button('Choose avatar', 'avatar') + '<label>Partner name</label>' +
        field('name', 'Partner name', s.profileDraft.name, 'maxlength="24" placeholder="Partner" autocomplete="off"') +
        '<p>Saved on this computer only.</p>' +
        actions(button(editing ? 'Save' : 'Continue', 'save-profile', 'primary'),
          button(editing ? 'Cancel' : 'Skip', 'skip-profile')) + '</div>';
    }
    case 'Settings':
    case 'Unlink confirm':
      return title('Settings') +
        group(row('Partner name', 'user', button(esc(s.name), 'edit-profile', 'profile-name', 'aria-label="Edit partner name"')) +
          row('Partner avatar', 'user', button(esc(s.avatar) + ' Change', 'avatar')) +
          row('Theme', 'palette', select('theme', 'Theme', ['System','Light','Dark'], theme, true))) +
        group(switchRow('Notifications', 'bell', 'notifications') + switchRow('Hide message text', 'eye', 'hide') +
          switchRow('Sound', 'volume', 'sound') + switchRow('Full quiet', 'moon', 'quiet') +
          row('Auto-clear', 'clock', select('auto', 'Auto-clear', ['Never','1 hour','8 hours','24 hours'], s.settings.auto)) +
          switchRow('Start at login', 'power', 'login')) +
        group(row('Send log', 'log', button('Send', 'log')) +
          (paired ? row('Unlink', 'unlink', button('Unlink', 'unlink', 'danger')) : '') +
          row('Quit', 'power', button('Quit', 'quit')));
    case 'Avatar picker':
      return title('Choose avatar') +
        field('search', 'Search emoji', s.search, 'placeholder="Search emoji" autocomplete="off"') +
        '<div class="categories">' + select('category', 'Emoji category', ['All', ...Object.keys(categories)], s.category, true) +
        '</div><div class="avatar-results">' + avatarResults(side, s, dark) + '</div>';
    default: {
      const presence = !server ? 'Unknown' : other.online ? 'Online' : 'Offline';
      const status = {
        Sending: 'Sending…', Sent: 'Sent', 'Held offline': 'Held for partner',
      }[s.view];
      const blocked = ['Sending', 'Update needed'].includes(s.view);
      return '<div class="heading"><div class="identity"><div class="avatar">' + esc(s.avatar) +
        '</div><div class="identity-text"><h2>' + esc(s.name) + '</h2><div class="presence"><i class="' +
        presence.toLowerCase() + '"></i>' + presence + '</div></div></div>' + tools + '</div>' +
        (!server ? info('Server offline', 'warning') : '') +
        (s.view === 'Update needed' ? info('<strong>Update needed</strong><br>Install the latest version to send messages.', 'warning') : '') +
        '<div class="message"><div class="message-top"><span>' + (s.message ? 'Just now' : '') + '</span>' +
        (s.message ? button(icon('x'), 'clear', 'icon', 'aria-label="Clear message"') : '') + '</div><p>' +
        (s.message ? esc(s.message) : '<span class="muted">No message yet</span>') + '</p></div>' +
        field('reply', 'Reply', s.draft, 'maxlength="150" rows="2" placeholder="Write a reply…" ' + (blocked ? 'disabled' : ''), true) +
        '<div class="sendrow"><span class="send-status" role="status">' + (status || '') +
        '</span><span class="counter">' + counter(s.draft) + '</span>' +
        button('Send', 'send', 'primary', blocked ? 'disabled' : '') + '</div>' +
        ((!server || !other.online || s.view === 'Held offline') ? '<p class="retention">Only the latest message is kept.</p>' : '');
    }
  }
}

export function counter(draft) {
  return draft.length >= 120 ? draft.length + '/150' : '';
}

export function confirmation(side, dark) {
  const { button } = controls(side, dark);
  const content = '<h3>Unlink your partner?</h3><p>This clears your messages. You’ll need to pair again to reconnect.</p>' +
    '<div class="actions">' + button('Cancel', 'settings') + button('Unlink', 'confirm-unlink', 'danger') + '</div>';
  if (side && has('fluent-dialog', 'fluent-dialog-body')) {
    return '<fluent-dialog class="content-dialog" aria-label="Unlink your partner">' +
      '<fluent-dialog-body>' + content + '</fluent-dialog-body></fluent-dialog>';
  }
  return '<div class="content-dialog" role="dialog" aria-modal="true" aria-label="Unlink your partner">' + content + '</div>';
}
