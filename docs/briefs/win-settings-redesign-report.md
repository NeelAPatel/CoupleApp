# Windows settings redesign report

Implemented the single scrolling settings page, live profile header, embedded profile and avatar editing, settings cards, unlink confirmation, and About expander. Removed the four old settings pages and updated `docs/ui-spec.md`.

Build: `dotnet build windows/LittleHearts -p:Platform=x64 -p:RestoreIgnoreFailedSources=true -o <temp folder>` succeeded. Core tests: 41 passed, 4 skipped. NuGet reported that its vulnerability service index was unreachable. The app was not launched, as requested.
