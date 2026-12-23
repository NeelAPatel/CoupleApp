# Review fixes for the last change. Edit the code; do not try to build (the sandbox blocks it; Claude builds). No commit.

`WidgetPreview.cs`:
1. `Offset.X` on XAML handoff visuals overrides layout and stays after stop. Use `ElementCompositionPreview.SetIsTranslationEnabled` and animate `Translation.X`; reset `Translation` in `Cancel`.
2. After fading old text, the visual's Opacity stays 0, so new text is invisible. Stop the animation and set visual Opacity 1. Hide the mail with `Visibility`, not XAML `Opacity` mixed with visual Opacity.
3. The clip is on the TextBlock, whose width is the text's width, so short text does not reveal in step with the mail. Put `words` in its own `Canvas` host (fills the text column, height 20; no XAML layout clipping), clip the host's visual for both reveal and scroll, and keep the mail outside it. Set `words.Width` to the host width when trimming; full text width while scrolling; update on size change.
4. A width change during an arrival (the widget grows from 56 to 188) cancels it. In `SizeChanged`, if an arrival is running, restart the arrival at the new size (clear `words.Text` first so nothing fades); only a plain scroll may just cancel.
`MainPlugin.cs`:
5. In `Update`, also set the settings sample's width, so a test message shows in the live preview.
6. Regression: the settings page lost what Neel asked for. Restore from `git show HEAD:windows/widbar/WidBarWidget1.ExtensionApp/MainPlugin.cs`: the "Live preview" card layout and subtitle, the bold "Taskbar" header, Fluent `HeaderIcon` on each card, and the slider plus `NumberBox` for width (dimmed when disabled).
