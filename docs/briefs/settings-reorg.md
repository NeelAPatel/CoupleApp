# Settings reorganisation (both apps)

Approved by Neel, 24 December 2026. Settings only: nothing is added or removed. Windows first, Mac follows on branch `settings-reorg`. Keep names, order and grouping the same on both; use each system's own controls.

## Shared layout

| Order | Section | Contents |
|---|---|---|
| 1 | **Us** | Avatar header (click to edit), Pairing ID (copy), Unlink partner; no group heading |
| 2 | **Messages** | Auto-clear; **Notifications** (on/off on its header) with Hide message, Hide partner name, Test notification, Open system notification settings |
| 3 | **Personalization** | **Appearance**: Theme, Background; **Animations**: Message sent, Sent animation starts from |
| 4 | **App** | **System**: Start at login, Show in taskbar (Mac: keep its own equivalents in the System tab); **About**: Version, Send log |

Also:
- "Notifications" appears once as a heading.
- Version value is right-aligned; row icons line up.
- Profile editors: Cancel and Save sit directly under the fields.
- Edit partner: no greyed "On" while it says "Not sent yet".
- Unpaired: hide what is hidden today (partner header, Unlink); Pairing ID stays.

## Windows

- One scrolling page. Stock WinUI and Community Toolkit `SettingsExpander` / `SettingsCard`, following Fluent guidance. Icons: Fluent UI System Icons (`FluentIcons.WinUI`, already used), at 16/20/24.
- The avatar header stays at the top, always visible.
- `SettingsExpander`, collapsed by default: **Us** (items: Pairing ID, Unlink partner), **Appearance**, **Animations**, **System**, **About** (items: Version, Send log).
- **Messages** is a text heading (BodyStrong) over an Auto-clear `SettingsCard` and a **Notifications** `SettingsExpander` whose header holds the on/off switch. Items: Hide message, Hide partner name, Test notification, Windows notifications (Open Windows settings). Keep today's "turned off in Windows" description on the header and today's enable/disable behaviour.
- **Personalization** heads Appearance and Animations; **App** heads System and About. All three group headings share the BodyStrong style and margin `1,26,0,2`, in addition to the panel’s 4 px spacing.
- The page may scroll even when collapsed. Keep the default 560 x 760 window size and the Toolkit's usual 4 px spacing between cards.
- The two header avatar columns are 160 wide (long names stay on one line), and the Notifications expander sets the Toolkit wrap threshold to 0 so its switch stays beside the header.
- Editors: fields and the Cancel/Save row are one top-aligned stack that scrolls if the window is short. No bottom-pinned action bar.
- `SettingsProfileEditor.cs`: smallest possible edit (another branch is changing partner profile sync).

## Coder notes (Windows)

- Files: `windows/LittleHearts/SettingsWindow.xaml`, `SettingsWindow.xaml.cs`, `Views/SettingsProfileEditor.cs`. Check nothing else depends on the elements you move.
- Add `run-test.ps1` at the repo root of this worktree, copied from `../about-you/run-test.ps1` with `about-you` replaced by `settings-reorg` (mutex, data folder, `LITTLEHEARTS_PROFILE`, `LITTLEHEARTS_TEST_NAME=Win@settings-reorg`). No `LITTLEHEARTS_OPEN`.
- Build `windows/LittleHearts/LittleHearts.csproj` (Debug) and run `windows/LittleHearts.Core.Tests`. Don't launch the app, don't commit, don't touch other worktrees.
- Reply with a short report: files changed, build and test results, anything that differs from this layout.
