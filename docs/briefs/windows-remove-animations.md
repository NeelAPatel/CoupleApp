# Windows: remove connected animations and the height morph

Work only in this worktree. Keep the diff small. Do not commit. Do not launch the app (Claude checks it).

1. Remove every connected animation (`ConnectedAnimationService`): the settings avatar, the avatar picker there and back, and the send flight in `PairedView`. Delete the code that only served them (pending flags, animation target properties, `AnimationElement` accessors if nothing else uses them). Sending a message must still show the sent row and sending state as now. The avatar picker then uses the same page transition as other drill-in pages (drill in, and the normal reverse on back), not `SuppressNavigationTransitionInfo`.
2. Remove the window height animation in `PanelWindow`: the panel still fits each view's height and stays anchored to the taskbar, but changes size at once. Delete the resize timer and clock if unused.
3. Keep the click-outside dismiss animation and the hover reveal of the dismiss button unchanged.
4. In `docs/plan.md` under "Later, not now", replace the height-change line with: Neel found the height morph good when the two sizes are close, but horrid between main and the much taller Settings; removed 23 December 2026, retry later. Add that connected animations were also removed, to revisit with animations later.

Check: `dotnet build windows/LittleHearts/LittleHearts.csproj` and `dotnet test windows/LittleHearts.Core.Tests` (if the sandbox blocks restore, say so).

Report: short; files changed, build/test result, anything unsure.

The app is running from bin/; do not stop it. If the build fails only because files are locked, add `-o` to a temp folder inside the worktree and delete it after.
