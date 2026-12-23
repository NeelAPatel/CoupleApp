Built the clickable mockup in [mockup/ui-v2/index.html](F:/LocalProj/CoupleApp/.worktrees/ui-mockup/mockup/ui-v2/index.html), with `style.css` and `app.js` in the same folder. No files outside that folder were changed, and no commit was made.

- **CDN dependencies:** None. Windows controls use hand-written Fluent-inspired styling rather than Fluent web components.
- **Verified:** JavaScript syntax passed `node --check`.
- **Not verified:** The headless Chrome attempt did not produce a usable rendered result, so visual rendering and interactions remain unverified. “More…” accepts an emoji as text; it does not open the system emoji picker.