# Windows message notifications

Work in this folder only (branch `win-notifications`). Read `CLAUDE.md`. Do not commit. Do not touch `macos/`, `shared/`, `relay/`, `windows/widbar/`, or any UI outside what is listed here. `docs/` is read-only for you: do not edit it (skip any docs change). Write the report to `win-notify-report.md` in the folder root and keep it updated. Print at most 150 lines per command.

## API (decided, do not change)
Use `Windows.UI.Notifications` (`ToastNotificationManager`), NOT `AppNotificationManager`: the latter fails on PCs without the full Windows App Runtime (WindowsAppSDK#6774, confirmed in Windows Sandbox). This app is unpackaged.
- AUMID: `LittleHearts` for profile `default`, else `LittleHearts.<profile>`.
- Register at startup: `HKCU\Software\Classes\AppUserModelId\<aumid>` with `DisplayName` = `Little Hearts` and `IconUri` = full path of the app icon PNG shipped next to the exe.
- `ToastNotificationManager.CreateToastNotifier(aumid)`. Build XML with `Windows.Data.Xml.Dom`, setting text through DOM APIs (never string concatenation of message or name). `ToastGeneric`, two text lines, optional `appLogoOverride` image with `hint-crop="circle"`.
- No actions, no reply box, no scenario, no custom audio.
- No COM activator. Keep a reference to the shown `ToastNotification`; its `Activated` event opens the panel (marshal to the UI thread). Clicking after the app has quit does nothing, which is accepted.
- Every notification call is wrapped so a failure never breaks the app; log the exception type and HResult, never message text or names.
- `notifier.Setting` can throw before the first toast has ever been shown; treat that as "unknown" (no warning).

## Settings: a "Notifications" section right after "Messages" in the Settings window
Match the existing section style and controls (SettingsCard etc.) exactly.

| Control | Default | Does |
|---|---|---|
| Notifications (toggle) | On | Off = no popups, and removes a shown one |
| Hide message (toggle) | Off | Body is `New message` |
| Hide partner name (toggle) | Off | Title is `Little Hearts`, no picture |
| Open Windows settings (button) | | launches `ms-settings:notifications` |
| Send test notification (button) | | local sample using the current toggles; sends nothing to the partner |

If `notifier.Setting` is not `Enabled`, say on the Notifications row that notifications are turned off in Windows. Store the three toggles with the existing settings; old saved settings must load with these defaults.

## Behaviour
- Title: partner's name as shown locally. Body: the message.
- Picture: partner's emoji avatar drawn in colour to a PNG (use the Microsoft Win2D package, `Microsoft.Graphics.Win2D`, with colour fonts enabled) under the profile's LocalAppData folder. No avatar = no picture.
- At most one notification: remove the old one before showing a new one.
- Notify once per message id. A message already stored when the app starts must not notify again.
- None while the panel is open. The test button still shows one.
- Remove the notification when: the panel opens, the message is cleared or auto-cleared, unlink, the app quits.
- Placeholder heart app icon PNG, matching the Mac app's heart (look in `macos/` for how it is drawn; read only). Do not change the tray icon.
- Put the decide-what-to-show logic (title, body, picture or not, whether to notify) in `LittleHearts.Core` with unit tests.

## Done when
`dotnet build` of `windows/LittleHearts` and `dotnet test windows/LittleHearts.Core.Tests` pass. The report lists files changed, test counts, and what was not verified.
