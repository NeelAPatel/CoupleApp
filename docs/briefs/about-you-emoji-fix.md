# Brief: fix the eaten first click (reproduced)

`windows/LittleHearts/Views/AvatarPickerView.cs`. Do not commit, switch branch or push. Do not run the app or send input. Keep your change to this file (a few lines); keep the diagnostic logging.

Reproduced with real mouse clicks on a fresh launch: first click, `SendInput` (Win+period) succeeds 6 ms after `input.Focus`, but the hidden input's `GotFocus` only arrives about 25 ms later, after the Button's focus events. The emoji panel flashes and disappears. Second click: same code, the panel stays.

    36.886 input.Focus result=True
    36.892 SendInput result=4
    36.904 button GotFocus / 36.906 button LostFocus
    36.913 input GotFocus
    36.928 FocusManager GotFocus TextBox

Likely cause: the keys are sent before the text box's focus and text input context have settled, and the panel is dismissed when they do.

Fix: send Win+period only after the input's `GotFocus` has fired for this click (pending flag), and then after a short `DispatcherQueueTimer` delay of 100 ms. If the input already has focus (no `GotFocus` will fire), use the same delayed send. One click must send exactly once. Log the send. App builds; Core tests pass.
