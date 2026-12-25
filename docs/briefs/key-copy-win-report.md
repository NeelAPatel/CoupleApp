# Saved key copy: Windows report

- Added an atomic DPAPI-protected local identity copy, restoration, corruption quarantine, and secret-free diagnostics.
- Unlink/reset remove copies and quarantined files first; uninstall keeps or erases the copy with the pairing.
- Updated the Windows uninstall text and local recovery documentation; added storage and uninstall regression coverage.
- `dotnet test windows/LittleHearts.Core.Tests/LittleHearts.Core.Tests.csproj --no-restore`: 94 passed, 3 failed, 20 skipped before the final three test cases were added. The failures are registry access denied in the sandbox; skipped tests require a relay or Mac.
- Focused `KeyCopyTests`: 12 passed.
- `dotnet format --verify-no-changes` on changed C# files could not connect to its build-host named pipe (access denied); no whole-file formatting was applied.
- Uninstall registry integration and formatting remain to be verified outside the sandbox. No commit was made.
