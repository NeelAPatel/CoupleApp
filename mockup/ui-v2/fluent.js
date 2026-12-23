const fluent = 'https://unpkg.com/@fluentui/web-components@3.1.3/dist/web-components-all.min.js';
const tokens = 'https://esm.sh/@fluentui/tokens@1.0.0-alpha.22';
const glass = 'https://cdn.jsdelivr.net/npm/glassy-liquid@0.1/dist/glassy-liquid.min.js';

export function loadLibraries(refresh, windows) {
  import(fluent).then(({ setTheme }) => {
    refresh();
    return import(tokens).then(({ webDarkTheme, webLightTheme }) => {
      const apply = () => {
        const dark = document.body.classList.contains('dark');
        setTheme({
          ...(dark ? webDarkTheme : webLightTheme),
          borderRadiusMedium: '4px',
          colorBrandForeground1: dark ? '#ffa7ca' : '#9a295b',
          colorBrandBackground: '#a62760',
          colorBrandBackgroundHover: '#8f204f',
          colorBrandBackgroundPressed: '#761740',
          colorBrandBackgroundSelected: '#8f204f',
          colorCompoundBrandBackground: '#a62760',
          colorCompoundBrandBackgroundHover: '#8f204f',
          colorCompoundBrandBackgroundPressed: '#761740',
          colorCompoundBrandStroke: dark ? '#ffa7ca' : '#a62760',
        }, windows);
      };
      new MutationObserver(apply).observe(document.body, { attributeFilter: ['class'] });
      apply();
    });
  }).catch(() => {});
  import(glass).then(refresh).catch(() => {});
}
