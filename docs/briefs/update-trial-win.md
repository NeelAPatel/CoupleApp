# Brief: Windows in-app update trial (1.1.0)

Read `AGENTS.md`, `docs/conventions.md`, `windows/LittleHearts.Core/BuildIdentity.cs`, `windows/installer/LittleHearts.iss`, `windows/build-installer.ps1` and the update code in `windows/LittleHearts/SettingsWindow.xaml.cs` first. Keep it small.

**Never** run an installer, launch the app, or touch the registry or `%LOCALAPPDATA%`. Build and test only. Do not commit.

## Goal
The app downloads an update, verifies its signature, runs a quiet Inno Setup install-over, is relaunched, and keeps its data. Tried with a separate test identity.

## 1. Third identity
- `WindowsBuildIdentity.UpdateTrial`, chosen by MSBuild `-p:LittleHeartsUpdateTrial=true` (define `LITTLEHEARTS_UPDATE_TRIAL`). Never together with the public identity: fail the build.
- Display name `Little Hearts Update Trial`; exe, folders, data root, mutex/event/login/notification/WidBar names use `LittleHeartsUpdateTrial` (or an `update-trial` form); test relay. No value may equal a Public or Developer value (add a test).
- Installer: new fixed AppId GUID, third branch in the `.iss` (`LittleHeartsUpdateTrial` define).
- `build-installer.ps1`: `-UpdateTrial` switch, `-Version X.Y.Z` override (default `VERSION`), `-UpdateFeed URL`, `-UpdatePublicKey BASE64`. The override must set the exe version and installer version. `VERSION` itself stays unchanged.

## 2. Update logic (in `LittleHearts.Core`, unit tested)
- Feed: `update.json` = `{"version":"1.1.1","file":"Name.exe","size":123,"sha256":"hex"}` plus `update.json.sig` = base64 ECDSA P-256 / SHA-256 signature over the exact `update.json` bytes (.NET `ECDsa`, IEEE P1363 format). Public key: base64 SubjectPublicKeyInfo.
- Verify the signature before using any field. Require: strictly newer version (reuse `ReleaseVersion` rules), plain file name (no path parts) fetched from the same feed folder, size cap (300 MB), exact size and SHA-256 of the download. Delete the file on any failure.
- Feed must be `https`. Plain `http` to `127.0.0.1` is allowed only under `LITTLEHEARTS_UPDATE_TRIAL`. No redirects off https.
- Download to `<data root>\update\`; clear that folder before each download. Keep the verified file open with read sharing until the installer has started.

## 3. App
- Feed URL and public key come only from build-time assembly metadata. When absent, behaviour is exactly as today (public and Developer builds do not change).
- When present: "Check for updates" reads the signed feed instead of GitHub; if newer, show an "Install update" button. It downloads, verifies and starts the installer with `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /RELAUNCH`. The installer's existing quit event closes the app. Short plain status text.
- Under `LITTLEHEARTS_UPDATE_TRIAL` only: command-line `--update-now` runs the same check-and-install code once after startup (a test hook, so no clicking is needed). Log outcomes to the app log (no URLs with secrets).
- `.iss`: a `[Run]` entry that starts the app (`nowait`) only when `/RELAUNCH` is on the command line, also when silent. Existing behaviour otherwise unchanged.

## 4. Signing tool
`windows/update-trial/sign-update.cs`, a .NET 10 file-based app: `keygen <privateKeyPath>` (writes PKCS#8 base64, prints only the public key) and `sign <privateKeyPath> <installerPath> <version> <outDir>` (writes `update.json` and `update.json.sig`, copies the installer). No key is ever stored in the repo.

## Check
- `dotnet test windows/LittleHearts.Core.Tests` (tests must include: valid update, tampered installer, tampered manifest, wrong key, same and older version, path in file name). Relay tests that need network may fail in the sandbox; say which.
- `dotnet build windows/LittleHearts/LittleHearts.csproj -c Release` for the default and `-p:LittleHeartsUpdateTrial=true`.
- `.github/scripts/format.sh windows`

End with a short report: files changed, commands run, results, anything not done.
