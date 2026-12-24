# App icon toast report

- Toast `IconUri` now points to `windows-256.png` in `AppContext.BaseDirectory`.
- Removed `notification-icon.png` and its project content entry.
- Confirmed no Windows references to the removed image or `CreateHeartIcon`.
- Release build: blocked by sandbox write denial in project `obj` folders; approval retry was rejected.
- Core tests: blocked by sandbox write denial in project `obj` folders.
