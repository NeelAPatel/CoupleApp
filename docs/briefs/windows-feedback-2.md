# Windows feedback, stage 2: motion

Work only in `windows/`. Built-in WinUI 3 / Windows App SDK motion first (Windows 11); custom code only where nothing built in does it. Do not commit, launch, or touch `macos/`.

## Problems reported
1. Clicking outside the panel should dismiss it, with a dismiss animation. (The hide-on-deactivate code exists but hides instantly. `LITTLEHEARTS_OPEN=1` keeps the panel open for testing; leave that.) Check the deactivate path really hides it in every case, including after the panel was opened from the tray and on every page. Animate the dismissal like a Windows 11 tray flyout (slide toward the taskbar / fade), then hide. Reopening mid-animation must work.
2. First run -> Enter code: the window snaps to a shorter height first, then the page slides in. First run -> Create code: snaps shorter, then the page fades in from the centre.
3. Main -> Settings: window and content just snap. The Mac morphs: the panel grows or shrinks smoothly while the content transitions, and the avatar travels from one screen to the other. Read `macos/Sources/CoupleApp/` for which elements it connects.

## Wanted
- Every page change: the window height animates smoothly to the new page's height, together with the page transition, never a snap before it. The bottom edge (next to the taskbar) stays put. Same transition style for Enter code and Create code.
- Main -> Settings and back: a connected animation for the avatar (`ConnectedAnimationService`, already used for the avatar picker).
- Respect the system "animation effects" setting: no animation when it is off.
- Do not animate over a size the user set by hand (today no fitting happens then).

## Check
`dotnet build windows/LittleHearts/LittleHearts.csproj`.

## Report
A few lines: approach for each item, anything that could flicker or that you are unsure about.
