# Fix `mockup/widbar-motion/index.html` (only this file; no commit)

Seen in a real browser at 1009x768:
1. Every "4x VIEW" box is empty (only dark bars). The 4x view must show the same slot, magnified and fully visible, with the avatar and badge in frame. Scale a copy of the true-size slot about a correct origin and size the box to fit it.
2. The heart badge sits at the **bottom** right of the avatar and shows a "1". It must be on the **top right** corner of the avatar, overlapping it slightly, with no number anywhere.
3. Extra stray heart glyphs exist in every card's DOM; only variation 05 has trailing hearts.
4. Make the styles visibly different: 01 is a plain pastel heart with **no** pill or circle behind it; 02 is the pill/InfoBadge (white heart on a filled circle). Every spawn must clearly grow from the badge's bottom-left corner (transform-origin), as if the avatar spawns it, then pulse.
5. The slot shows an empty inner dark rectangle beside the avatar in heart variations; remove it unless it is the hover plate, and then size it to the content.

Check your layout arithmetic carefully; if you can run a headless browser, screenshot and look (launch Chrome only with `--disable-features=AutofillAiWalletPrivatePasses,AutofillAmbientAutofill`).
