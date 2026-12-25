import AppKit
import LittleHeartsCore
import SwiftUI

final class SettingsTabViewController: NSTabViewController {
    private let model: AppModel

    init(model: AppModel) {
        self.model = model
        super.init(nibName: nil, bundle: nil)
        let specs: [(String, String, AnyView)] = [
            ("Us", "person.2", AnyView(SettingsUsView(model: model))),
            ("Messages", "message", AnyView(SettingsMessagesView(model: model))),
            ("Appearance", "paintbrush", AnyView(SettingsAppearanceView(model: model))),
            ("Animations", "sparkles", AnyView(SettingsAnimationsView(model: model))),
            ("System", "gearshape", AnyView(SettingsSystemView(model: model))),
            ("About", "info.circle", AnyView(SettingsAboutView(model: model))),
        ]
        for (title, symbol, view) in specs {
            let root = AnyView(view.frame(width: 500).fixedSize(horizontal: false, vertical: true))
            let hostingController = NSHostingController(rootView: root)
            hostingController.sizingOptions = [.preferredContentSize]
            let item = NSTabViewItem(viewController: hostingController)
            item.label = title
            item.image = NSImage(systemSymbolName: symbol, accessibilityDescription: title)
            addTabViewItem(item)
        }
        tabStyle = .toolbar
    }

    required init?(coder: NSCoder) {
        fatalError("init(coder:) has not been implemented")
    }

    override func viewWillAppear() {
        super.viewWillAppear()
        scheduleResize()
    }

    override func tabView(_ tabView: NSTabView, didSelect tabViewItem: NSTabViewItem?) {
        super.tabView(tabView, didSelect: tabViewItem)
        scheduleResize()
    }

    override func preferredContentSizeDidChange(for viewController: NSViewController) {
        super.preferredContentSizeDidChange(for: viewController)
        scheduleResize()
    }

    // Resizing during a layout pass throws, so wait for the next turn of the run loop.
    private func scheduleResize() {
        DispatchQueue.main.async { [weak self] in self?.resizeWindow() }
    }

    private func resizeWindow() {
        guard let window = view.window, tabViewItems.indices.contains(selectedTabViewItemIndex) else { return }
        let item = tabViewItems[selectedTabViewItemIndex]
        window.title = item.label
        guard let size = item.viewController?.preferredContentSize, size.height > 0 else { return }
        var frame = window.frameRect(forContentRect: NSRect(origin: .zero, size: size))
        frame.origin = NSPoint(x: window.frame.minX, y: window.frame.maxY - frame.height)
        if frame != window.frame { window.setFrame(frame, display: true) }
    }
}

private struct SettingsUsView: View {
    @ObservedObject var model: AppModel
    @State private var editor: SettingsEditor?
    @State private var showUnlinkConfirmation = false

    var body: some View {
        Group {
            if editor == .your {
                VStack(alignment: .leading, spacing: 0) {
                    Text("Your profile")
                        .font(.headline)
                        .padding(.horizontal, 22)
                        .padding(.top, 16)
                    YourProfileSettingsView(model: model) {
                        model.cancelYourProfileEdit()
                        editor = nil
                    }
                }
            } else if editor == .partner {
                VStack(alignment: .leading, spacing: 0) {
                    Text("Edit partner")
                        .font(.headline)
                        .padding(.horizontal, 22)
                        .padding(.top, 16)
                    PartnerProfileSettingsView(model: model) {
                        model.cancelPartnerProfileEdit()
                        editor = nil
                    }
                }
            } else {
                usForm
            }
        }
        .onDisappear {
            if editor == .your { model.cancelYourProfileEdit() }
            if editor == .partner { model.cancelPartnerProfileEdit() }
            editor = nil
        }
        .onChange(of: model.state.isPaired) { _, isPaired in
            if !isPaired {
                if editor == .your { model.cancelYourProfileEdit() }
                if editor == .partner { model.cancelPartnerProfileEdit() }
                editor = nil
            }
        }
    }

    private var usForm: some View {
        Form {
            if let error = model.actionError {
                Section {
                    Label(error, systemImage: "exclamationmark.circle")
                        .foregroundStyle(.red)
                        .accessibilityIdentifier("settingsError")
                }
            }

            Section {
                HStack(spacing: 0) {
                    profileAvatar(
                        emoji: model.state.ownAvatar, title: model.state.ownName ?? "Add your name",
                        label: "Edit your profile", identifier: "settingsYourProfileAvatar"
                    ) {
                        model.beginYourProfileEdit()
                        editor = .your
                    }
                    .frame(maxWidth: .infinity)
                    if model.state.isPaired {
                        VStack(spacing: 3) {
                            Image(systemName: "heart")
                                .foregroundStyle(AppPalette.accent)
                                .accessibilityHidden(true)
                            Image(systemName: "arrow.left.arrow.right")
                                .foregroundStyle(.secondary)
                                .accessibilityHidden(true)
                        }
                        .frame(width: 40)
                        profileAvatar(
                            emoji: model.state.avatar,
                            title: model.state.partnerNameOverride ?? model.state.partnerSentName ?? "Partner",
                            label: "Edit partner", identifier: "settingsPartnerAvatar"
                        ) {
                            model.beginProfileEdit()
                            editor = .partner
                        }
                        .frame(maxWidth: .infinity)
                    }
                }
                .frame(maxWidth: .infinity)
                .padding(.vertical, 4)
            }

            Section {
                LabeledContent("Pairing ID") {
                    HStack(spacing: 10) {
                        Text(pairingID).textSelection(.enabled)
                        Button("Copy") { copyPairingID() }
                            .disabled(model.state.supportId == nil)
                            .accessibilityIdentifier("copyPairingID")
                    }
                }
            }

            if model.state.isPaired {
                Section {
                    Button("Unlink partner…", role: .destructive) { showUnlinkConfirmation = true }
                        .accessibilityIdentifier("unlinkPartner")
                }
            }
        }
        .formStyle(.grouped)
        .alert("Unlink partner?", isPresented: $showUnlinkConfirmation) {
            Button("Cancel", role: .cancel) {}
                .accessibilityIdentifier("cancelUnlinkSettings")
            Button("Unlink", role: .destructive) { model.unlink() }
                .accessibilityIdentifier("confirmUnlinkSettings")
        } message: {
            Text("This can't be undone. You'll need to pair again.")
        }
    }

    private var pairingID: String {
        guard let id = model.state.supportId else { return "Not paired" }
        return Client.formattedSupportId(id)
    }

    private func copyPairingID() {
        guard let id = model.state.supportId else { return }
        NSPasteboard.general.clearContents()
        NSPasteboard.general.setString(Client.formattedSupportId(id), forType: .string)
    }

    private func profileAvatar(
        emoji: String?, title: String, label: String,
        identifier: String, action: @escaping () -> Void
    ) -> some View {
        VStack(spacing: 5) {
            AvatarButton(emoji: emoji, size: 54, label: label, identifier: identifier, action: action)
            Text(title).font(.caption).foregroundStyle(.secondary)
        }
    }
}

private enum SettingsEditor { case your, partner }

private struct SettingsMessagesView: View {
    @ObservedObject var model: AppModel

    var body: some View {
        Form {
            ErrorRow(model: model)

            Section {
                Picker(
                    "Auto-clear",
                    selection: Binding(
                        get: { model.state.autoClearHours },
                        set: model.setAutoClear
                    )
                ) {
                    Text("Never").tag(0)
                    Text("After 1 hour").tag(1)
                    Text("After 8 hours").tag(8)
                    Text("After 24 hours").tag(24)
                }
                .pickerStyle(.menu)
                .accessibilityIdentifier("autoClearPicker")
            }

            Section {
                Toggle("Notifications", isOn: $model.notificationsEnabled)
                    .accessibilityIdentifier("notificationsToggle")
                if model.notificationsEnabled, let message = model.notificationPermissionMessage {
                    Text(message)
                        .font(.caption)
                        .foregroundStyle(.secondary)
                        .accessibilityIdentifier("notificationPermissionMessage")
                }
                Toggle("Hide message", isOn: $model.hideNotificationMessage)
                    .dimmedWhenDisabled(!model.notificationsEnabled)
                    .accessibilityIdentifier("hideNotificationMessageToggle")
                Toggle("Hide partner name", isOn: $model.hideNotificationPartnerName)
                    .dimmedWhenDisabled(!model.notificationsEnabled)
                    .accessibilityIdentifier("hideNotificationPartnerNameToggle")
                Button("Test notification", action: model.sendTestNotification)
                    .dimmedWhenDisabled(!model.notificationsEnabled)
                    .accessibilityIdentifier("sendTestNotification")
                LabeledContent("Lock screen") {
                    Button("Open Mac settings") { openNotificationSettings() }
                        .accessibilityIdentifier("openNotificationSettings")
                }
            }
        }
        .formStyle(.grouped)
        // Re-read the permission in case it was changed in Mac settings.
        .onAppear { model.onRefreshNotificationAuthorization?() }
    }

    private func openNotificationSettings() {
        guard let url = URL(string: "x-apple.systempreferences:com.apple.Notifications-Settings.extension") else {
            return
        }
        NSWorkspace.shared.open(url)
    }
}

private struct SettingsAppearanceView: View {
    @ObservedObject var model: AppModel

    var body: some View {
        Form {
            ErrorRow(model: model)

            Section {
                Picker(
                    "Theme",
                    selection: Binding(
                        get: { model.state.theme },
                        set: model.setTheme
                    )
                ) {
                    ForEach(AppTheme.allCases, id: \.self) { theme in
                        Text(theme.rawValue).tag(theme)
                    }
                }
                .pickerStyle(.segmented)
                .accessibilityIdentifier("themePicker")
            }

            Section("Menu bar") {
                Picker("Show", selection: $model.menuBarIconOnly) {
                    Text("Avatar only").tag(true)
                    Text("Avatar and message").tag(false)
                }
                .pickerStyle(.menu)
                .accessibilityIdentifier("menuBarShowPicker")
                Picker("Widest width", selection: $model.menuBarWidthLimit) {
                    ForEach(AppModel.menuBarWidthOptions, id: \.self) { width in
                        Text("\(width)").tag(width)
                    }
                }
                .pickerStyle(.menu)
                .accessibilityIdentifier("menuBarWidthPicker")
                Toggle("Avatar circle", isOn: $model.menuBarCircleEnabled)
                    .accessibilityIdentifier("menuBarCircleToggle")
                if model.menuBarCircleEnabled {
                    ColorPicker("Circle color", selection: $model.menuBarCircleColor, supportsOpacity: false)
                        .accessibilityIdentifier("menuBarCircleColorPicker")
                }
            }
        }
        .formStyle(.grouped)
    }
}

private struct SettingsAnimationsView: View {
    @ObservedObject var model: AppModel

    var body: some View {
        Form {
            ErrorRow(model: model)
            Section { AnimationsSettingsView(model: model) }
        }
        .formStyle(.grouped)
    }
}

private struct SettingsSystemView: View {
    @ObservedObject var model: AppModel
    @State private var showUninstallConfirmation = false
    @State private var keepPairing = true

    var body: some View {
        Form {
            ErrorRow(model: model)
            Section {
                Toggle(
                    "Start at login",
                    isOn: Binding(
                        get: { model.startsAtLogin },
                        set: model.setStartsAtLogin
                    )
                )
                .dimmedWhenDisabled(!AppStorageIdentity.supportsLoginItem)
                .accessibilityIdentifier("startAtLoginToggle")
                Toggle("Show in Dock", isOn: $model.showInDock)
                    .accessibilityIdentifier("showInDockToggle")
            }
            Section {
                Button("Uninstall \(AppStorageIdentity.displayName)…", role: .destructive) {
                    keepPairing = true
                    showUninstallConfirmation = true
                }
                .accessibilityIdentifier("uninstallLittleHearts")
            }
        }
        .formStyle(.grouped)
        .sheet(isPresented: $showUninstallConfirmation) {
            VStack(alignment: .leading, spacing: 16) {
                Text("Uninstall \(AppStorageIdentity.displayName)?").font(.title2).bold()
                Toggle("Keep pairing for reinstall", isOn: $keepPairing)
                if keepPairing {
                    VStack(alignment: .leading, spacing: 8) {
                        Text(
                            "These stay on this computer: your pairing keys, your name and picture, and your settings. Messages and your partner's name and picture are erased. Reinstall within 30 days to stay linked."
                        )
                        .fixedSize(horizontal: false, vertical: true)
                        Text("Files left:").bold()
                        ForEach(uninstallFiles, id: \.self) {
                            Text($0).textSelection(.enabled).fixedSize(horizontal: false, vertical: true)
                        }
                    }
                } else {
                    Text(
                        "Unlinks your partner and erases everything \(AppStorageIdentity.displayName) saved on this computer."
                    )
                    .fixedSize(horizontal: false, vertical: true)
                }
                HStack {
                    Spacer()
                    Button("Cancel", role: .cancel) { showUninstallConfirmation = false }
                    Button("Move to Trash", role: .destructive) {
                        showUninstallConfirmation = false
                        model.requestUninstall(keepPairing: keepPairing)
                    }
                }
            }
            .padding(24)
            .frame(width: 480)
        }
    }

    private var uninstallFiles: [String] {
        let root = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
            .appendingPathComponent(AppStorageIdentity.supportFolderName)
            .appendingPathComponent(
                StorageProfile.component(ProcessInfo.processInfo.environment["COUPLE_PROFILE"] ?? "default"))
        let home = FileManager.default.homeDirectoryForCurrentUser.path
        func abbreviated(_ url: URL) -> String {
            url.path.replacingOccurrences(of: home, with: "~", options: [.anchored])
        }
        let bundle = Bundle.main.bundleIdentifier ?? AppStorageIdentity.bundleIdentifier
        return [
            abbreviated(root.appendingPathComponent("secrets.json")),
            abbreviated(root.appendingPathComponent("secrets.backup.json")),
            abbreviated(root.appendingPathComponent("state.json")), "~/Library/Preferences/\(bundle).plist",
        ]
    }
}

private struct SettingsAboutView: View {
    @ObservedObject var model: AppModel

    var body: some View {
        Form {
            ErrorRow(model: model)
            Section {
                LabeledContent("Version", value: appVersion)
                Button("Check for updates", action: model.checkForUpdates)
                    .disabled(model.isCheckingForUpdates)
                    .accessibilityIdentifier("checkForUpdates")
                if let message = model.updateMessage {
                    Text(message)
                        .font(.caption)
                        .foregroundStyle(.secondary)
                        .accessibilityIdentifier("updateStatus")
                }
                if model.showReleaseLink {
                    Button("View latest release", action: model.openLatestRelease)
                        .accessibilityIdentifier("viewLatestRelease")
                }
                Button("Send log…", action: model.exportLog)
                    .accessibilityIdentifier("sendLog")
            }
        }
        .formStyle(.grouped)
    }

    private var appVersion: String {
        Bundle.main.infoDictionary?["CFBundleShortVersionString"] as? String
            ?? Bundle.main.infoDictionary?["CFBundleVersion"] as? String
            ?? "Development"
    }
}

private struct ErrorRow: View {
    @ObservedObject var model: AppModel

    var body: some View {
        if let error = model.actionError {
            Section {
                Label(error, systemImage: "exclamationmark.circle")
                    .foregroundStyle(.red)
                    .accessibilityIdentifier("settingsError")
            }
        }
    }
}

extension View {
    // Grouped forms do not dim a disabled row's label by themselves.
    fileprivate func dimmedWhenDisabled(_ isDisabled: Bool) -> some View {
        disabled(isDisabled).opacity(isDisabled ? 0.45 : 1)
    }
}

private struct YourProfileSettingsView: View {
    @ObservedObject var model: AppModel
    let onClose: () -> Void

    var body: some View {
        VStack(spacing: 0) {
            Form {
                if let error = model.actionError {
                    Section { Label(error, systemImage: "exclamationmark.circle").foregroundStyle(.red) }
                }
                Section {
                    VStack(spacing: 6) {
                        SystemEmojiAvatarButton(
                            emoji: model.ownProfileAvatarDraft, size: 84,
                            label: "Choose your avatar", identifier: "yourProfileAvatar"
                        ) {
                            model.updateOwnProfileAvatar($0)
                        }
                        Text(
                            model.ownProfileAvatarDraft?.isEmpty == false ? "Click to change emoji" : "Click to change"
                        ).font(.caption).foregroundStyle(.secondary)
                        if let emoji = model.ownProfileAvatarDraft, !emoji.isEmpty {
                            Button("Remove emoji") {
                                model.removeOwnAvatar()
                            }
                        }
                    }
                    .frame(maxWidth: .infinity)
                    TextField(
                        "Name",
                        text: Binding(
                            get: { model.ownProfileNameDraft },
                            set: model.updateOwnProfileName
                        )
                    )
                    .textFieldStyle(.roundedBorder)
                    .accessibilityLabel("Name")
                    .accessibilityIdentifier("yourProfileNameField")
                    Text("Your partner sees this with your next message.")
                        .font(.footnote)
                        .foregroundStyle(.secondary)
                }
            }
            .formStyle(.grouped)
            .padding(.top, 10)

            HStack {
                Button("Cancel", action: onClose)
                    .buttonStyle(.glass)
                    .accessibilityIdentifier("cancelYourProfile")
                Spacer()
                Button("Save") {
                    model.saveYourProfile()
                    onClose()
                }
                .buttonStyle(.glassProminent)
                .keyboardShortcut(.defaultAction)
                .disabled(!model.canSaveYourProfile)
                .accessibilityIdentifier("saveYourProfile")
            }
            .padding(.horizontal, 22)
            .padding(.bottom, 16)
        }
    }
}

private struct PartnerProfileSettingsView: View {
    @ObservedObject var model: AppModel
    let onClose: () -> Void

    var body: some View {
        VStack(spacing: 0) {
            Form {
                if let error = model.actionError {
                    Section { Label(error, systemImage: "exclamationmark.circle").foregroundStyle(.red) }
                }
                Section {
                    VStack(spacing: 6) {
                        SystemEmojiAvatarButton(
                            emoji: model.usingPartnerAvatarDraft
                                ? model.state.partnerSentAvatar : model.profileAvatarDraft, size: 84,
                            label: "Choose partner avatar", identifier: "partnerProfileAvatar"
                        ) {
                            model.updatePartnerAvatarDraft($0)
                        }
                        Text(
                            (model.usingPartnerAvatarDraft ? model.state.partnerSentAvatar : model.profileAvatarDraft)?
                                .isEmpty == false ? "Click to change emoji" : "Click to change"
                        ).font(.caption).foregroundStyle(.secondary)
                        if let emoji =
                            (model.usingPartnerAvatarDraft ? model.state.partnerSentAvatar : model.profileAvatarDraft),
                            !emoji.isEmpty
                        {
                            Button("Remove emoji") {
                                model.removePartnerAvatar()
                            }
                        }
                    }
                    .frame(maxWidth: .infinity)
                    TextField(
                        "Name",
                        text: Binding(
                            get: { model.profileNameDraft },
                            set: model.updatePartnerNameDraft
                        )
                    )
                    .textFieldStyle(.roundedBorder)
                    .accessibilityLabel("Name")
                    .accessibilityIdentifier("partnerNameField")
                    Text("Only you see these changes.")
                        .font(.footnote)
                        .foregroundStyle(.secondary)
                }

                Section("Use what your partner chose") {
                    VStack(alignment: .leading, spacing: 4) {
                        Toggle(
                            "Their name",
                            isOn: Binding(
                                get: { model.usingPartnerNameDraft },
                                set: model.setUsePartnerName
                            )
                        )
                        .disabled(model.state.partnerSentName == nil)
                        .opacity(model.state.partnerSentName == nil ? 0.45 : 1)
                        Text(model.state.partnerSentName ?? "Not sent yet")
                            .font(.caption)
                            .foregroundStyle(.secondary)
                    }
                    VStack(alignment: .leading, spacing: 4) {
                        Toggle(
                            "Their emoji",
                            isOn: Binding(
                                get: { model.usingPartnerAvatarDraft },
                                set: model.setUsePartnerAvatar
                            ))
                        Text(model.state.partnerSentAvatar ?? "App icon")
                            .font(.caption)
                            .foregroundStyle(.secondary)
                    }
                }
            }
            .formStyle(.grouped)
            .padding(.top, 10)

            HStack {
                Button("Cancel", action: onClose)
                    .buttonStyle(.glass)
                    .accessibilityIdentifier("cancelPartnerEdit")
                Spacer()
                Button("Save") {
                    model.savePartnerProfile()
                    onClose()
                }
                .buttonStyle(.glassProminent)
                .keyboardShortcut(.defaultAction)
                .accessibilityIdentifier("savePartnerProfile")
            }
            .padding(.horizontal, 22)
            .padding(.bottom, 16)
        }
    }
}
