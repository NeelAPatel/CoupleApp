# Little Hearts

Little Hearts is a small app for two people. Send each other a short "miss you" message from your Mac or Windows PC, over the internet. Each message is up to 150 characters and only the latest one is kept.

- **Mac:** macOS 26 or newer, Apple silicon (M1 or later).
- **Windows:** Windows 11.

## Download

Go to the [latest release](https://github.com/NeelAPatel/LittleHearts/releases/latest) and download:

| Computer | File |
|---|---|
| Mac | `LittleHearts-<version>.dmg` |
| Windows | `LittleHearts-Setup-<version>.exe` |

## Install on a Mac

1. Open the `.dmg` file and drag **Little Hearts** into **Applications**.
2. Open **Little Hearts** from Applications. macOS will block it, because the app is not signed with a paid Apple developer account. This is expected.
3. Open **System Settings > Privacy & Security**, scroll down to the **Security** section, and click **Open Anyway** next to the Little Hearts message. Enter your password or use Touch ID.
4. Click **Open** when asked again. You only need to do this once.

Apple's own steps are in [Safely open apps on your Mac](https://support.apple.com/102445).

## Install on Windows

1. Run `LittleHearts-Setup-<version>.exe`.
2. Windows SmartScreen may say it protected your PC. This is expected, because the app is not signed with a paid code-signing certificate.
3. Click **More info**, then **Run anyway**.
4. Follow the installer. It installs for your user only and does not need an administrator password.

## Pair with your partner

1. Each person opens Little Hearts and sets their own name and avatar.
2. One person creates a pairing code. The other person enters it before it expires (10 minutes).
3. Both screens show the same few emoji. Check that they match on both computers, then confirm.

To pair again, or to stop, either person can unlink from Settings. Unlinking asks you to confirm twice, because it cannot be undone. It deletes the link, the keys and any held message on both computers.

## Updates

Open Settings and click **Check for updates**. If a newer version exists, the app shows a button that opens the latest release page. Download the new installer and run it. Your pairing and settings are kept.

## Limits and privacy

- The server is a free service and may be slow or unavailable sometimes. It holds only the latest message, and only until your partner receives it.
- The server supports up to 100 couples. If it is full, pairing will fail until there is room.
- A link with no connection for 30 days is removed.
- Messages are encrypted on your computers. The server only sees scrambled text. Keys never leave your computer.
- The server does not store IP addresses or message text in its logs.

## Uninstall

- **Mac:** quit Little Hearts, then drag it from Applications to the Trash. Unlink first if you want your partner's computer to know.
- **Windows:** open **Settings > Apps > Installed apps**, find Little Hearts, and choose **Uninstall**.

## Contributing

Bug reports are welcome. Code changes are by invitation only. See [CONTRIBUTING.md](CONTRIBUTING.md) first.

## License

[MIT](LICENSE)
