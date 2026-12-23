# Mac app report (checked by Claude, 22 December 2026)

Built by Codex (`gpt-6-luna`, high/xhigh). `gpt-6.1-terra` medium stopped early in four runs and wrote almost nothing.

- `swift test`: 13 passed, including two real clients on the local relay (`COUPLE_RELAY_TEST`), before the last one-line cleanup; after it, 12 passed and that one was skipped.
- Includes the 6-character code, support ID, local log and "Send log". Default relay is the live one.
- Claude fixed: your own sent message replaced the partner's; the built app exited at launch.
- The app launches and connects to the local relay. **Screens not yet checked by eye.** Not yet tried against the live relay or the Windows app.
