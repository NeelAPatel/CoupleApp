<div align="center">

<img src="docs/images/icon.svg" width="96" alt="">

# Little Hearts

**Short notes to keep two little hearts connected.**

[![Latest version](https://img.shields.io/github/v/release/NeelAPatel/LittleHearts?label=version)](https://github.com/NeelAPatel/LittleHearts/releases/latest)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](LICENSE)

### [Download the latest version](https://github.com/NeelAPatel/LittleHearts/releases/latest)

<img src="docs/images/panel-mac.png" width="380" alt="The Little Hearts panel on a Mac, showing a note from a partner and a reply">

</div>

Pair once, no account. Notes are encrypted on your computers, up to 150 characters, and only the latest one is kept.

## Download

Get the file for your computer from the [latest release](https://github.com/NeelAPatel/LittleHearts/releases/latest):

| Computer | Needs | File |
|---|---|---|
| Mac | macOS 26 or newer, Apple silicon (M1 or later) | `LittleHearts-<version>.dmg` |
| Windows | Windows 11 | `LittleHearts-Setup-<version>.exe` |

## Install on a Mac

macOS will warn you about Little Hearts the first time. That is expected: the app is not signed with a paid Apple developer account. Follow the steps in order. You only do this once.

**The three macOS warnings you will see, in order:**

<table>
<tr>
<td width="33%" valign="top"><img src="docs/images/mac-1-not-opened.png" alt="Little Hearts.app Not Opened box with Move to Trash and Done buttons"><br><b>1.</b> Click <b>Done</b></td>
<td width="33%" valign="top"><img src="docs/images/mac-2-privacy-security.png" alt="Privacy &amp; Security settings with an Open Anyway button"><br><b>2.</b> Click <b>Open Anyway</b> in System Settings</td>
<td width="33%" valign="top"><img src="docs/images/mac-3-open-anyway.png" alt="Open Little Hearts.app box with an Open Anyway button"><br><b>3.</b> Click <b>Open Anyway</b></td>
</tr>
</table>

### 1. Copy the app to Applications

1. In your **Downloads** folder, double-click **LittleHearts-`<version>`.dmg**.
2. A window opens with two icons. **Drag the Little Hearts icon onto the Applications folder.**
3. If another app offers to install it for you, click **Cancel** and drag it yourself.

### 2. Try to open it (macOS will block it)

1. Open **Finder**, click **Applications** on the left, and double-click **Little Hearts**.
2. A box says **"Little Hearts.app" Not Opened**. Click **Done**. Do **not** click *Move to Trash*.

### 3. Allow it

1. Click the **Apple menu ()** at the top left of your screen, then **System Settings**.
2. Click **Privacy & Security** in the list on the left.
3. Scroll down to **Security**. Next to *"Little Hearts.app" was blocked to protect your Mac*, click **Open Anyway**.
4. A box asks **Open "Little Hearts.app"?** Click **Open Anyway** again. Do **not** click *Move to Trash*.
5. Enter your Mac password, or use Touch ID.

### 4. Find it

Little Hearts has no window or Dock icon. **Look for the small heart at the top right of your screen**, in the menu bar, and click it.

Your Mac will say **Login Item Added**. That means Little Hearts starts by itself when you log in.

If something looks different, see Apple's [Safely open apps on your Mac](https://support.apple.com/102445).

## Install on Windows

Windows may warn you about Little Hearts the first time. That is expected: the app is not signed with a paid code-signing certificate. You do not need an administrator password.

### 1. Run the installer

1. Open your **Downloads** folder (press the **Windows key + E**, then click **Downloads** on the left).
2. Double-click **LittleHearts-Setup-`<version>`.exe**.

If your web browser says the file is not commonly downloaded, choose to **keep** it.

### 2. If you see a blue warning

Not every PC shows this. If yours does not, go to step 3.

1. A blue box says **Windows protected your PC**.
2. Click the small **More info** link under the message.
3. Click the **Run anyway** button that appears at the bottom.

### 3. Finish installing

1. Do not change anything. Click **Next** on each page, then click **Install**.
2. On the last page, leave **Open Little Hearts** ticked and click **Finish**.

### 4. Find it

**Look for the small heart at the bottom right of your screen**, next to the clock, and click it. If you do not see it, click the **^** arrow there first.

Little Hearts starts by itself when you log in.

## Pair with your partner

1. Each person opens Little Hearts.
2. One person creates a pairing code. The other person enters it before it expires (10 minutes).
3. Both screens show the same few emoji. Check that they match on both computers, then confirm.
4. Each person sets their own name and avatar. The name starts as your computer account name and cannot be blank.

To pair again, or to stop, either person can unlink from Settings. Unlinking asks you to confirm, because it cannot be undone. It deletes the link, the keys, any held message, and both names and avatars on both computers.

## Updates

Open Settings and click **Check for updates**. If a newer version exists, the app shows a button that opens the latest release page. Download the new installer and run it. Your pairing and settings are kept.

## Limits and privacy

- The server is a free service and may be slow or unavailable sometimes. It holds only the latest message, and only until your partner receives it.
- The server supports up to 100 couples. If it is full, pairing will fail until there is room.
- A link with no connection for 30 days is removed.
- Messages are encrypted on your computers. The server only sees scrambled text. Keys never leave your computer.
- The server does not store IP addresses or message text in its logs.

## Uninstall

- **Mac:** quit Little Hearts, then drag it from Applications to the Trash. This leaves your data behind, including `~/Library/Application Support/io.github.neelapatel.littlehearts/default/secrets.json`, `~/Library/Application Support/io.github.neelapatel.littlehearts/default/secrets.backup.json`, `~/Library/Application Support/io.github.neelapatel.littlehearts/default/state.json`, and `~/Library/Preferences/io.github.neelapatel.littlehearts.plist`. Unlink first if you want your partner's computer to know. Or use **Settings > System > Uninstall Little Hearts** inside the app, which moves it to the Trash. Leave **Keep pairing for reinstall** checked to keep your pairing, your name and picture, and settings in those files; messages and your partner's name and picture are erased, and you stay linked if you reinstall within 30 days. Uncheck it to unlink and erase everything.
- **Windows:** open **Settings > Apps > Installed apps**, find Little Hearts, and choose **Uninstall**. Leave **Keep pairing for reinstall** checked to keep your pairing, your name and picture, and settings in `%LOCALAPPDATA%\LittleHearts\default\state.dat` and `%LOCALAPPDATA%\LittleHearts\default\keys.dat`. Messages and your partner's name and picture are erased. Reinstall within 30 days to stay linked. Uncheck it to unlink and erase everything.

## Contributing

Bug reports are welcome. Code changes are by invitation only. See [CONTRIBUTING.md](CONTRIBUTING.md) first.

## License

[MIT](LICENSE)
