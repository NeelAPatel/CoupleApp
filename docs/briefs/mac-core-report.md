# Mac app report (checked by Claude, 22 December 2026)

Built by Codex (`gpt-6-luna`, xhigh). `gpt-6.1-terra` medium stopped early in four runs and wrote almost nothing.

- `swift test`: 12 passed, including two real clients on the local relay (`COUPLE_RELAY_TEST`).
- Claude fixed: your own sent message replaced the partner's; the built app exited at launch.
- The app launches and connects to the local relay. **Screens not yet checked by eye.**
- Still to do: 6-character code, support ID, log and "Send log".
