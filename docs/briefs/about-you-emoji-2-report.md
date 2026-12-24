# About You emoji follow-up

- Cause: The first-click failure and movement are not proven. The picker previously inserted a collapsed text box into the layout and requested the panel immediately after focusing it, both plausible contributors.
- Fix: Keep the input laid out in the instruction slot, check that it is loaded, laid out and focused before requesting the emoji panel, and request panel dismissal after a valid selection. Both Settings editors use the shared picker. Microsoft documents [TryShow](https://learn.microsoft.com/en-us/uwp/api/windows.ui.viewmanagement.core.coreinputview.tryshow) and [TryHide](https://learn.microsoft.com/en-us/uwp/api/windows.ui.viewmanagement.core.coreinputview.tryhide) as requests that may be rejected.
- Verified: Core tests passed (49 passed, 8 skipped); Windows app built successfully to a separate folder. NuGet vulnerability lookup was unavailable. Removal of the separate build output was blocked by automatic approval review.
- Not verified: Interactive first-pick behavior, panel dismissal, flashing, and window movement in either Settings editor. The running test instance was left untouched.
