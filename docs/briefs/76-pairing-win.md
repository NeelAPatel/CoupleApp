# Brief 76.1: build the 1.0.5 pairing fixes (Windows and relay server)

Scope report: `76-pairing-win-scope-report.md`. Where this brief differs from it, this brief wins. Keep it small: no new record types, generations or recovery screens. No message format change. Set `VERSION` to 1.0.5.

## Saved data (items 1 and 3), shared behaviour with the Mac
- A saved state that decrypts but is missing fields the app always writes, or claims to be paired while missing a key, partner key or token, is damaged: restore from the key copy.
- Delete the key copy only when the state is complete JSON that is clearly unpaired, or on explicit unlink/cancel. Never when damaged, locked or unsure.
- "Keep pairing" uninstall: if the state cannot be trusted and there is no good copy, keep the files (existing `KeepFilesException` path). Never trim or delete the only good copy.
- If the key copy no longer matches the state and cannot be rewritten, remove it.
- Flush the temp file to disk before the rename in `Storage.WriteAsync`.
- A restored pairing that the relay no longer knows resets to unpaired (test it).
- Real states written by 1.0.3 and 1.0.4 must still load. Test with fixtures matching their fields.

## Item 2: drop during pairing (server)
While a pairing attempt exists, a Durable Object alarm cancels it (`failPair(..., 'cancelled')`) when either side's socket has sent no ping for 90 seconds (attach time counts as the first). Close the stale socket. One alarm serves this and the daily link cleanup; neither may starve the other. Never touch a completed link. Also expire attempts from the alarm. Check the Windows app resets on `pair.failed` on every pairing screen, including after confirming.

## Item 4: the 100-couple limit (server)
`MAX_PAIRS` counts completed links only for refusing new couples. Unfinished attempts have a separate cap of the same number. Completed links must never exceed `MAX_PAIRS`: if it is full at final confirm, fail the pairing using existing messages only, so 1.0.3 and 1.0.4 apps reset cleanly (`error` `full` and/or `pair.failed` `cancelled`; check the app handles what you send).

## Item 5: start with Windows after Keep pairing reinstall
Keep uninstall leaves the identity-specific Run value (both `UninstallCleanup` and the `.iss` delete it today). Full uninstall still deletes it. On install, if the value already exists, point it at the installed exe with `--login`; never create it in the installer. Also check the Windows "disabled in Startup Apps" choice is not overwritten.

## Checks
Run `server` tests and typecheck, the Windows unit tests, the Windows Developer app build, the installer build if Inno Setup is present, and `.github/scripts/format.sh windows`. Write `76-pairing-win-report.md` (short): changes, test results, what was not tested, and the exact behaviour the Mac must match.

## Limits
Never touch, stop, run or read the data of the installed public "Little Hearts". Do not run installers or the GUI. Never deploy a relay. No git commits.
