# Emoji picker third investigation

**Cause likely, not proven:** The log shows focus returning to a Button; focusing inside its click handler may let the button reclaim focus after the handler, dismissing the pane. The log does not establish the first dismissal mechanism. Deferring both focus and TryShow until after the click is a targeted fix shared by all three editors. Focus and activation logging remains for a retest.

**Code decisions:** Keep the transparent, laid-out TextBox and instruction overlay as the existing input target without layout movement; its reliability is unverified. Keep dispatcher deferral, now including focus, and retain the focus check. Removed forced UpdateLayout and the synchronous focus. Keep EmojiPanelOpen and the deactivation timer to prevent the tray hiding while the pane activates; activation resets the flag, which can still become stale and needs live verification. Keep TryHide after selection to request dismissal. Keep the avatar and pencil buttons for mouse and keyboard access; they may take focus, so focus is moved after their click. Before f1cbcf8 the picker used a 1-pixel transparent input and simulated Win+period; the current API avoids simulated input.

Microsoft documents [TryShow](https://learn.microsoft.com/en-us/uwp/api/windows.ui.viewmanagement.core.coreinputview.tryshow) as a request that can fail when the app is not foreground, and [desktop support](https://learn.microsoft.com/en-us/windows/apps/desktop/modernize/winrt-api-desktop-app-support) for GetForCurrentView without a CoreWindow. No documented first-show fix was found; acceptance is not proof the pane stays open.

**Verified:** Core tests passed: 49 passed, 8 skipped. Separate app build succeeded; NuGet vulnerability metadata was unavailable. Automatic approval review rejected removal of `.emoji3-build`, so the output remains.

**Not verified:** Actual first-click behavior, insertion, dismissal, focus, tray hiding, and movement in the running app. No user input was sent and no process was stopped.
