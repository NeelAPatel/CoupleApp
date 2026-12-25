# Saved key copy: Mac report

Rules 1–9 implemented. Pairing cleanup removes the recovery copy and `.bad` files; keep-pairing uninstall preserves the copy and removes `.bad` files. Added cleanup and relaunch coverage.

Verification: `swift test --disable-sandbox` (caches under `macos/.cache`).
