# Design libraries for mockups

Use these for every mockup (decided 2026-12-22, checked that day). Mockups guide layout and flow; the final look is judged in the native WinUI 3 and SwiftUI builds.

## Windows
| Need | Use | Notes |
|---|---|---|
| Controls | `@fluentui/web-components@3.1.3` (Microsoft, MIT) | CDN: `https://unpkg.com/@fluentui/web-components@3.1.3/dist/web-components-all.min.js`, exports `setTheme` |
| Theme tokens | `@fluentui/tokens@1.0.0-alpha.22` | `https://esm.sh/@fluentui/tokens@1.0.0-alpha.22` |
| Icons | `@fluentui/svg-icons@1.1.348` | `https://unpkg.com/@fluentui/svg-icons@1.1.348/icons/<name>_20_regular.svg` |
| Reference for sizes and materials | WinUI 3 Gallery app, Microsoft's Windows Design Kit (Figma) | Fluent web is Fluent 2, so set WinUI metrics by hand: 32px controls, 4px control corners, 8px window corners |

## macOS
| Need | Use | Notes |
|---|---|---|
| Glass and controls | `glassy-liquid@0.1` (MIT, young project) | `https://cdn.jsdelivr.net/npm/glassy-liquid@0.1/dist/glassy-liquid.min.js`. Styled after iOS 26, so size it down to macOS |
| Icons | `lucide-static@1.95.0` | `https://unpkg.com/lucide-static@1.95.0/icons/<name>.svg`. SF Symbols are licensed for Apple-platform apps, not web pages |
| Reference | Apple Design Resources, macOS UI kit (Figma/Sketch) | https://developer.apple.com/design/resources/ |

## Not chosen
- `fluent-svelte`: closer to WinUI, but alpha, stalled and needs a build step.
- GlassKit, liquid-glass-react, WebGL glass effects: effects or iOS looks without the controls needed here.

## Sketching
If an idea is hard to describe, draw it in Excalidraw (excalidraw.com) and paste the picture into the thread.
