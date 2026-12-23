# Windows settings polish 2 report

- Replaced `FluentIcons.WinUI` controls with Segoe Fluent `FontIcon` glyphs and removed the package. Theme uses the paintbrush (E771) and Unlink the link glyph (E71B).
- Removed panel profile editing and made the panel avatars plain circles. The first-run avatar picker remains editable.
- Embedded the 1,644-item `shared/emoji.json` catalog. The picker searches entry words, keeps category controls and Recent fixed, and uses one scrolling virtualized `GridView` with debounced filtering.
- Replaced the partner reset button with a staged checkmark `ToggleButton`. It starts on when there is no local name or avatar override, and direct edits turn it off. Changes remain staged until Save.
- Source XAML parsed, the emoji JSON parsed, and no FluentIcons references remain. Built and launched by Claude.
