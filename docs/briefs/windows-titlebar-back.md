# Windows: stock TitleBar back button

The current back button uses `NavigationBackButtonNormalStyle`, a legacy square-cornered style. Replace it with the stock WinUI 3 `TitleBar` control's back button (`IsBackButtonVisible`, `BackRequested`), which is what Windows 11 apps use. Windows App SDK is 2.7.2. No custom templates, styles or icons.

- One `TitleBar` in `PanelWindow.xaml`, the first row, above the notices. No title text or icon.
- It shows only when the current page had a back button (Enter code, Settings, avatar picker, Edit partner, and any other with a back arrow). Collapsed otherwise, so those pages gain no empty space.
- Each page keeps what its back button did (including cancelling a join on Enter code and the avatar return animation). A virtual member on `PanelPage` is enough.
- Remove all per-page back buttons.
- The panel's height fitting must include the TitleBar (see `ContentHeight`, which adds `Notices`).
- The window has no system title bar (`SetBorderAndTitleBar(true, false)`); keep that. No caption buttons.
- Enter code must still focus its first cell on arrival.

Do not commit, launch or build (the app is running and locks the exe). Report in a few lines.
