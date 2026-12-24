# Avatar first click: reproduced and fixed

**Reproduced** on a fresh launch with real mouse clicks: the first click's emoji panel vanished, the second stayed. A temporary log showed the Win+period keys were sent about 25 ms before the hidden text box had actually received focus. The exact Windows step that closes the panel was not observed.

**Fix** (`Views/AvatarPickerView.cs`): send Win+period 100 ms after the text box's `GotFocus`; after a pick, send Escape to close the panel (`CoreInputView.TryHide` returned true but left it open). Temporary logging removed.

**Verified:** About you, two fresh launches without logging (three more with it): one click opens the panel, one pick sets the avatar, panel closes. Pencil button and the Settings profile page also worked, with logging in. App builds, Core tests 49 passed, 8 relay tests skipped.

**Not verified:** partner avatar picker (same control), opening from the tray (test launches opened the panel directly), flashing beyond what still screenshots show.
