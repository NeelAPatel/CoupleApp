Updated the paired Mac screen in [PairedView.swift](../../macos/Sources/CoupleApp/PairedView.swift) and [PanelRootView.swift](../../macos/Sources/CoupleApp/PanelRootView.swift).

- Partner timestamps no longer show a clock; sent status is a checkmark with “Sent” accessibility label and tooltip.
- Timestamps update through `TimelineView`: today’s short time, “Yesterday,” or abbreviated month and day.
- Added the edge-to-edge filled paired header; paired notices now sit below it. Other screens retain their padding.
- `swift build` passed. `swift test` passed: 19 tests, 0 failures, 1 relay integration test skipped.
- Used caches under `macos/.cache`; didn’t commit or launch the app.
After Claude's check: removed a negative top padding that pushed the header off the panel, restored the screen fade, and shared the notices view. Screenshot taken with sample data.
