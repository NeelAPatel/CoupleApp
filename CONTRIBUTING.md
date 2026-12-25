# Contributing to Little Hearts

Thanks for looking. Little Hearts is a small app for one couple, so it grows slowly and on purpose.

## Reporting bugs

Bug reports are welcome. Please open an issue on GitHub Issues with:

- what you did,
- what you expected,
- what happened instead,
- your computer (Mac or Windows) and app version.

Do not put keys, pairing codes or personal messages in an issue.

## Code changes

Code changes are by invitation only. Please open an issue first to talk about the idea. Unrequested pull requests may be closed.

## Building and testing

Each part lives in its own folder.

| Part | Folder | Build | Test |
|------|--------|-------|------|
| Mac app (Swift, SwiftUI) | `macos/` | `sh build-app.sh` | `sh run-test.sh` (needs a test build: `LITTLEHEARTS_TEST_BUILD=1 sh build-app.sh`) |
| Windows app (C#, WinUI 3) | `windows/LittleHearts/` | `dotnet build windows/LittleHearts/LittleHearts.csproj` | `dotnet test windows/LittleHearts.Core.Tests` and `dotnet test windows/LittleHearts.Avatar.Tests` |
| Relay (Cloudflare Worker) | `server/` | `npm install` | `npm test` and `npm run typecheck`; run locally with `npm run dev` |

The Mac app needs Xcode. The Windows app needs the .NET SDK listed in its project file. The relay needs Node.js.

The message format is in `shared/protocol.md`, with shared test cases in `shared/testvectors.json`. A change to the format is not finished until both apps pass those tests.

## Branch rules

- `main` holds releases only.
- `dev` is the working branch.
- Work on a short branch off `dev`, then merge it into `dev`.
- Keep commits few: one commit for each finished piece of work.
- Names, versions and formatting: see [docs/conventions.md](docs/conventions.md).
- Never commit keys, passwords or personal details. The repo is public.
