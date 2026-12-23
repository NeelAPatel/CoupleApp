import { controls, esc, has } from './controls.js';

const apple = '<svg viewBox="0 0 24 24" aria-hidden="true"><path fill="currentColor" d="M17.1 12.4c0-2 1.6-3 1.7-3.1-1-1.5-2.6-1.7-3.2-1.7-1.4-.2-2.7.8-3.4.8-.7 0-1.8-.8-3-.8-1.5 0-2.9.9-3.7 2.3-1.6 2.8-.4 7 1.2 9.2.8 1.1 1.7 2.3 2.8 2.2 1.1 0 1.6-.7 3-.7s1.8.7 3 .7 2-1.1 2.7-2.2c.9-1.2 1.2-2.4 1.3-2.5-.1 0-2.4-1-2.4-4.2ZM14.7 6c.6-.8 1-1.8.9-2.8-.9 0-2.1.6-2.8 1.4-.6.7-1.1 1.7-1 2.7 1.1.1 2.2-.5 2.9-1.3Z"/></svg>';
const start = '<svg viewBox="0 0 24 24" aria-hidden="true"><path fill="#0078d4" d="M2 2h9v9H2zm11 0h9v9h-9zM2 13h9v9H2zm11 0h9v9h-9z"/></svg>';
const edge = '<svg viewBox="0 0 24 24" aria-hidden="true"><path fill="#087dd1" d="M22 17.5A10 10 0 1 1 21.7 8C19 4.5 13 5 10 9c-3 4 .4 9 4.4 9 2 0 3.7-.4 5.3-1.3 1.3-.8 2.7-.4 2.3.8Z"/><path fill="#1cb994" d="M2 12A10 10 0 0 1 12 2c5 0 10 3.4 10 8.2 0 1.4-.9 2.5-2.3 2.5H9c.2-1.9 1.3-3.1 3.6-3.1 1.8 0 2.9 1.1 3.8 1.1 0-2-2.3-3.7-5.3-3.7-4.5 0-8 2-9.1 5Z"/></svg>';
const files = '<svg viewBox="0 0 24 24" aria-hidden="true"><path fill="#edab29" d="M2 5h8l2 3h10v12H2Z"/><path fill="#ffd365" d="M3 9h18v10H3z"/><path fill="#4d9cda" d="M7 14h10v5H7z"/></svg>';
const taskView = '<svg viewBox="0 0 24 24" aria-hidden="true"><rect x="3" y="5" width="13" height="13" rx="2" fill="none" stroke="currentColor" stroke-width="1.5"/><path d="M19 8h2v13H8v-2" fill="none" stroke="currentColor" stroke-width="1.5"/></svg>';

export function chrome(side, s, dark) {
  const { button, icon } = controls(side, dark);
  const avatar = side ? icon('heart') : esc(s.avatar);
  const label = '<span class="tray-avatar">' + avatar + (s.badge ? '<b>♥</b>' : '') + '</span>';
  const preview = !side && !s.settings.quiet && s.message
    ? '<span class="tray-text">' + esc([...s.message].slice(0, 30).join('')) + '</span>' : '';
  const tray = button(label + preview, 'tray', 'tray', 'aria-label="Little Hearts" aria-expanded="' + s.open + '" aria-haspopup="menu"');
  if (side) {
    return '<div class="taskbar"><div class="taskicons" aria-hidden="true">' + start + icon('search') +
      taskView + files + edge + '</div><div class="system-icons">' + icon('chevron') + tray +
      '<span class="system-cluster">' + icon('wifi') + icon('volume') + icon('battery') + '</span>' +
      '<span class="clock">9:41 AM<br>12/22/2026</span></div></div>';
  }
  return '<div class="menubar"><div class="finder">' + apple +
    '<strong>Finder</strong><span>File</span><span>Edit</span><span>View</span><span>Go</span><span>Window</span><span>Help</span></div>' +
    '<div class="system-icons">' + tray + icon('wifi') + icon('battery') + icon('sliders') +
    '<span class="clock">Tue Dec 22  9:41 AM</span></div></div>';
}

export function contextMenu(side, dark) {
  const { button, appearance } = controls(side, dark);
  const items = [['Open','open'], ['Settings','settings'], ['Quit','quit']];
  if (side && has('fluent-menu-list', 'fluent-menu-item')) {
    return '<fluent-menu-list aria-label="Little Hearts">' + items.map(([label, action]) =>
      '<fluent-menu-item data-action="' + action + '">' + label + '</fluent-menu-item>').join('') + '</fluent-menu-list>';
  }
  if (!side && has('glass-menu', 'glass-menu-item')) {
    return '<glass-menu open placement="bottom-end" ' + appearance + '>' +
      '<span slot="trigger" class="menu-anchor"></span>' + items.map(([label, action]) =>
        '<glass-menu-item value="' + action + '">' + label + '</glass-menu-item>').join('') + '</glass-menu>';
  }
  return '<div role="menu" aria-label="Little Hearts">' + items.map(([label, action]) =>
    button(label, action, '', 'role="menuitem"')).join('') + '</div>';
}

export function notification(side, s, dark) {
  const { button, icon } = controls(side, dark);
  const app = '<span class="notification-mark">' + icon('heart') + '</span>';
  return '<div class="notice-top">' + app + '<span>Little Hearts</span><small>now</small>' +
    button(icon('x'), 'dismiss', 'icon', 'aria-label="Dismiss notification"') + '</div>' +
    button('<span class="notice-copy"><strong>' + esc(s.name) + '</strong><span>' +
      (s.settings.hide ? 'New message' : esc(s.message)) + '</span></span>',
      'read', 'notice-body', s.settings.sound ? '' : 'title="Sound off"');
}
