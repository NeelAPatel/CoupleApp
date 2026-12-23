export const esc = value => String(value).replace(/[&<>"']/g, char => ({
  '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;',
})[char]);

export const has = (...tags) => tags.every(tag => customElements.get(tag));

const paths = {
  heart: 'M20.8 4.6a5.5 5.5 0 0 0-7.8 0l-1 1-1-1a5.5 5.5 0 0 0-7.8 7.8l1 1L12 21l7.8-7.6 1-1a5.5 5.5 0 0 0 0-7.8Z',
  settings: 'M12 8a4 4 0 1 0 0 8 4 4 0 0 0 0-8ZM12 2v3m0 14v3M2 12h3m14 0h3M5 5l2 2m10 10 2 2m0-14-2 2M7 17l-2 2',
  x: 'm6 6 12 12M18 6 6 18',
  back: 'm15 18-6-6 6-6',
  wifi: 'M2 8a16 16 0 0 1 20 0M5 12a11 11 0 0 1 14 0m-11 4a6 6 0 0 1 8 0m-4 4h.01',
  battery: 'M3 7h16v10H3zM22 10v4M6 10h10v4H6z',
  search: 'M15.5 15.5 21 21M17 10a7 7 0 1 1-14 0 7 7 0 0 1 14 0Z',
  volume: 'M3 9h4l5-4v14l-5-4H3zm13 0a4 4 0 0 1 0 6m2-9a8 8 0 0 1 0 12',
  sliders: 'M3 7h5m4 0h9M3 17h9m4 0h5M8 4v6m8 4v6',
  user: 'M16 8a4 4 0 1 1-8 0 4 4 0 0 1 8 0ZM4 21v-2a4 4 0 0 1 4-4h8a4 4 0 0 1 4 4v2',
  bell: 'M18 8a6 6 0 0 0-12 0c0 7-3 7-3 9h18c0-2-3-2-3-9m-8 12a2 2 0 0 0 4 0',
  folder: 'M2 6h8l2 3h10v11H2z',
  info: 'M12 11v6m0-10h.01M22 12a10 10 0 1 1-20 0 10 10 0 0 1 20 0Z',
  generic: 'M4 4h16v16H4zM8 9h8m-8 6h8',
};

const iconNames = {
  settings: ['settings', 'settings'], x: ['x', 'dismiss'], back: ['chevron-left', 'chevron_left'],
  battery: ['battery-full', 'battery_10'], volume: ['volume-2', 'speaker_2'],
  sliders: ['sliders-horizontal', 'options'], user: ['user-round', 'person'],
  palette: ['palette', 'color'], bell: ['bell', 'alert'], eye: ['eye-off', 'eye_off'],
  moon: ['moon', 'weather_moon'], clock: ['clock', 'clock'], power: ['power', 'power'],
  log: ['file-text', 'document'], unlink: ['unlink', 'link_dismiss'],
  wifi: ['wifi', 'wifi_1'], chevron: ['chevron-up', 'chevron_up'],
};

export function icon(side, name) {
  const [mac, win] = iconNames[name] || [name, name];
  const url = side
    ? 'https://unpkg.com/@fluentui/svg-icons@1.1.348/icons/' + win + '_20_regular.svg'
    : 'https://unpkg.com/lucide-static@1.95.0/icons/' + mac + '.svg';
  return '<span class="glyph" aria-hidden="true"><svg viewBox="0 0 24 24"><path d="' +
    (paths[name] || paths.generic) + '"/></svg><img alt="" src="' + url + '"></span>';
}

export function controls(side, dark) {
  const appearance = 'appearance="' + (dark ? 'dark' : 'light') + '"';
  function button(label, action, kind = '', attrs = '') {
    const tag = side && has('fluent-button') ? 'fluent-button'
      : !side && has('glass-button') ? 'glass-button' : 'button';
    let config = 'type="button"';
    if (tag === 'fluent-button') {
      config = 'appearance="' + (kind === 'primary' ? 'primary' : kind === 'icon' || kind === 'tray' ? 'subtle' : 'secondary') + '"';
    }
    if (tag === 'glass-button') {
      const variant = { primary: 'prominent', icon: 'plain', tray: 'plain', 'notice-body': 'plain' }[kind] || 'glass';
      config = appearance + ' size="small" variant="' + variant + '"';
    }
    return '<' + tag + ' class="control ' + kind + '" ' + config + ' ' + attrs +
      ' data-action="' + action + '">' + label + '</' + tag + '>';
  }

  function field(key, label, value, attrs = '', multiline = false) {
    const base = ' data-field="' + key + '" aria-label="' + label + '" ' + attrs;
    if (side && has(multiline ? 'fluent-textarea' : 'fluent-text-input')) {
      const tag = multiline ? 'fluent-textarea' : 'fluent-text-input';
      return '<' + tag + base + ' value="' + esc(value) + '"></' + tag + '>';
    }
    if (multiline) return '<textarea' + base + '>' + esc(value) + '</textarea>';
    return '<input' + base + ' value="' + esc(value) + '">';
  }

  function toggle(key, label, checked) {
    const tag = side ? 'fluent-switch' : 'glass-switch';
    const attrs = ' data-setting="' + key + '" aria-label="' + label + '"' + (checked ? ' checked' : '');
    if (has(tag)) return '<' + tag + attrs + (side ? '' : ' ' + appearance) + '></' + tag + '>';
    return '<input type="checkbox" role="switch"' + attrs + '>';
  }

  function select(key, label, values, value, segmented = false) {
    const attrs = ' data-setting="' + key + '" aria-label="' + label + '"';
    if (side && has('fluent-dropdown', 'fluent-listbox', 'fluent-option')) {
      return '<fluent-dropdown' + attrs + '><fluent-listbox>' +
        values.map(item => '<fluent-option value="' + item + '"' + (item === value ? ' selected' : '') +
          '>' + item + '</fluent-option>').join('') + '</fluent-listbox></fluent-dropdown>';
    }
    if (!side && segmented && has('glass-segmented', 'glass-segment')) {
      return '<glass-segmented ' + appearance + attrs + ' value="' + value + '">' +
        values.map(item => '<glass-segment value="' + item + '">' + item + '</glass-segment>').join('') +
        '</glass-segmented>';
    }
    return '<select' + attrs + '>' + values.map(item =>
      '<option' + (item === value ? ' selected' : '') + '>' + item + '</option>').join('') + '</select>';
  }

  return { button, field, toggle, select, appearance, icon: name => icon(side, name) };
}
