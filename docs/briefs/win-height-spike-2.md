# Brief: finish the height spike

`spikes/height/` is incomplete (see `win-height-spike-report.md`). Read `win-height-spike.md` again and finish all of it. The hand test is only useful if every mode really does what it says.

1. **Mode 3 (animated panel) must be real.** Suggested route, check it against the API (winui plugin, `F:\LocalProj\CoupleApp\.worktrees\_refs\`):
   - Fully transparent window: no title bar or border (`OverlappedPresenter.SetBorderAndTitleBar(false,false)`), and a custom `SystemBackdrop` subclass that sets a transparent composition brush on the target. Window height fixed at the tallest page.
   - Inside it, a bottom-aligned `Grid` with rounded corners holding a `SystemBackdropElement` (acrylic/mica as the real app) behind the `Frame`; animate the panel height per frame or with composition, whichever keeps the backdrop and content in step.
   - Clicks on empty space: `SetWindowRgn` limited to the panel rectangle (in physical pixels, updated with the animation), so clicks outside reach the app underneath and `Deactivated` fires. In this mode, close (hide) on deactivation; the controls window must bring it back. Note the effect on shadow.
2. **Mode 4:** lay the page out at the destination height before the animation starts (fixed height on the frame, aligned so it does not reflow or jump), and animate only the window.
3. **Mode 2:** shrink when the transition really ends (e.g. the incoming page's transition storyboard or `Loaded` plus the documented duration if there is no event; say which), and handle content changes on the same page (search results, expander).
4. **Mode 1:** copy the real app's `OnNavigated`/`QueueContentResize`/`FitContent`/`ResizeAndPosition` closely, including taskbar anchoring.
5. All modes retarget from the current height when interrupted; switching mode resets the panel and reopens it.

Then build, start the exe once, confirm the process stays alive for 10 seconds in each mode if you can switch from a command-line argument (add `--mode N`), and close only the processes you started. Rewrite `win-height-spike-report.md` with the facts.
