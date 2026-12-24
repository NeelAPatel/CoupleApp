import AppKit
import LittleHeartsCore
import SwiftUI

private enum SettingsPage: Hashable {
    case yourProfile
    case editPartner
}

struct SettingsView: View {
    @ObservedObject var model: AppModel
    @State private var path: [SettingsPage] = []

    var body: some View {
        NavigationStack(path: $path) {
            SettingsHomeView(model: model, path: $path)
                .navigationTitle("Settings")
                .toolbar {
                    // An empty item keeps the tall glass title bar on the first page.
                    ToolbarItem(placement: .navigation) {
                        Color.clear.frame(width: 1, height: 28).accessibilityHidden(true)
                    }
                    .sharedBackgroundVisibility(.hidden)
                }
                .navigationDestination(for: SettingsPage.self) { page in
                    switch page {
                    case .yourProfile:
                        YourProfileSettingsView(model: model) { path.removeLast() }
                            .navigationTitle("Your profile")
                    case .editPartner:
                        PartnerProfileSettingsView(model: model) { path.removeLast() }
                            .navigationTitle("Edit partner")
                    }
                }
                .onChange(of: path) { previous, current in
                    if previous.contains(.yourProfile) && !current.contains(.yourProfile) {
                        model.cancelYourProfileEdit()
                    }
                    if previous.contains(.editPartner) && !current.contains(.editPartner) {
                        model.cancelPartnerProfileEdit()
                    }
                    // Opening a page from a mouse click should not leave the clicked
                    // avatar as the window's first responder. Controls remain tabbable.
                    DispatchQueue.main.async { NSApp.keyWindow?.makeFirstResponder(nil) }
                }
        }
        .toolbarBackgroundVisibility(.visible, for: .windowToolbar)
        .frame(minWidth: 500, minHeight: 560)
        .onAppear {
            DispatchQueue.main.async { NSApp.keyWindow?.makeFirstResponder(nil) }
        }
    }
}

private struct SettingsHomeView: View {
    @ObservedObject var model: AppModel
    @Binding var path: [SettingsPage]
    @State private var showUnlinkConfirmation = false

    var body: some View {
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
                    profileAvatar(emoji: model.state.ownAvatar, title: "You",
                                  label: "Edit your profile", identifier: "settingsYourProfileAvatar") {
                        model.beginYourProfileEdit()
                        path.append(.yourProfile)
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
                        profileAvatar(emoji: model.state.avatar, title: "Partner",
                                      label: "Edit partner", identifier: "settingsPartnerAvatar") {
                            model.beginProfileEdit()
                            path.append(.editPartner)
                        }
                        .frame(maxWidth: .infinity)
                    }
                }
                .frame(maxWidth: .infinity)
                .padding(.vertical, 4)
            }

            Section("Messages") {
                Picker("Auto-clear", selection: Binding(
                    get: { model.state.autoClearHours },
                    set: model.setAutoClear
                )) {
                    Text("Never").tag(0)
                    Text("After 1 hour").tag(1)
                    Text("After 8 hours").tag(8)
                    Text("After 24 hours").tag(24)
                }
                .pickerStyle(.menu)
                .accessibilityIdentifier("autoClearPicker")
            }

            Section("Animations") {
                AnimationsSettingsView(model: model)
            }

            Section("Notifications") {
                Toggle("Notifications", isOn: $model.notificationsEnabled)
                    .accessibilityIdentifier("notificationsToggle")
                if model.notificationsEnabled, let message = model.notificationPermissionMessage {
                    Text(message)
                        .font(.caption)
                        .foregroundStyle(.secondary)
                        .accessibilityIdentifier("notificationPermissionMessage")
                }
                Toggle("Hide message", isOn: $model.hideNotificationMessage)
                    .disabled(!model.notificationsEnabled)
                    .accessibilityIdentifier("hideNotificationMessageToggle")
                Toggle("Hide partner name", isOn: $model.hideNotificationPartnerName)
                    .disabled(!model.notificationsEnabled)
                    .accessibilityIdentifier("hideNotificationPartnerNameToggle")
                LabeledContent("Lock screen") {
                    Button("Open Mac settings") { openNotificationSettings() }
                        .accessibilityIdentifier("openNotificationSettings")
                }
                Button("Send test notification", action: model.sendTestNotification)
                    .disabled(!model.notificationsEnabled)
                    .accessibilityIdentifier("sendTestNotification")
            }
            // Re-read the permission in case it was changed in Mac settings.
            .onAppear { model.onRefreshNotificationAuthorization?() }

            Section("Appearance") {
                Picker("Theme", selection: Binding(
                    get: { model.state.theme },
                    set: model.setTheme
                )) {
                    ForEach(AppTheme.allCases, id: \.self) { theme in
                        Text(theme.rawValue).tag(theme)
                    }
                }
                .pickerStyle(.segmented)
                .accessibilityIdentifier("themePicker")
            }

            Section("Menu bar") {
                Toggle("Avatar circle", isOn: $model.menuBarCircleEnabled)
                    .accessibilityIdentifier("menuBarCircleToggle")
                if model.menuBarCircleEnabled {
                    ColorPicker("Circle color", selection: $model.menuBarCircleColor, supportsOpacity: false)
                        .accessibilityIdentifier("menuBarCircleColorPicker")
                }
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
            }

            Section("Startup") {
                Toggle("Start at login", isOn: Binding(
                    get: { model.startsAtLogin },
                    set: model.setStartsAtLogin
                ))
                .accessibilityIdentifier("startAtLoginToggle")
                Toggle("Show in Dock", isOn: $model.showInDock)
                    .accessibilityIdentifier("showInDockToggle")
            }

            if model.state.isPaired {
                Section("Partner") {
                    Button("Unlink partner…", role: .destructive) { showUnlinkConfirmation = true }
                        .accessibilityIdentifier("unlinkPartner")
                }
            }

            Section("About") {
                LabeledContent("Version", value: appVersion)
                LabeledContent("Pairing ID") {
                    HStack(spacing: 10) {
                        Text(pairingID).textSelection(.enabled)
                        Button("Copy") { copyPairingID() }
                            .disabled(model.state.supportId == nil)
                            .accessibilityIdentifier("copyPairingID")
                    }
                }
                Button("Send log…", action: model.exportLog)
                    .accessibilityIdentifier("sendLog")
            }
        }
        .formStyle(.grouped)
        .padding(.top, 10)
        .alert("Unlink partner?", isPresented: $showUnlinkConfirmation) {
            Button("Cancel", role: .cancel) { }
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

    private func openNotificationSettings() {
        guard let url = URL(string: "x-apple.systempreferences:com.apple.Notifications-Settings.extension") else { return }
        NSWorkspace.shared.open(url)
    }

    private var appVersion: String {
        Bundle.main.infoDictionary?["CFBundleShortVersionString"] as? String
            ?? Bundle.main.infoDictionary?["CFBundleVersion"] as? String
            ?? "Development"
    }

    private func copyPairingID() {
        guard let id = model.state.supportId else { return }
        NSPasteboard.general.clearContents()
        NSPasteboard.general.setString(Client.formattedSupportId(id), forType: .string)
    }

    private func profileAvatar(emoji: String?, title: String, label: String,
                               identifier: String, action: @escaping () -> Void) -> some View {
        VStack(spacing: 5) {
            AvatarButton(emoji: emoji, size: 54, label: label, identifier: identifier, action: action)
            Text(title).font(.caption).foregroundStyle(.secondary)
        }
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
                        SystemEmojiAvatarButton(emoji: model.ownProfileAvatarDraft, size: 84,
                                                label: "Choose your avatar", identifier: "yourProfileAvatar") {
                            model.updateOwnProfileAvatar($0)
                        }
                        Text("Click to change emoji").font(.caption).foregroundStyle(.secondary)
                        if let emoji = model.ownProfileAvatarDraft, !emoji.isEmpty {
                            Button("Remove emoji") {
                                model.removeOwnAvatar()
                            }
                        }
                    }
                    .frame(maxWidth: .infinity)
                    TextField("Name", text: Binding(
                        get: { model.ownProfileNameDraft },
                        set: model.updateOwnProfileName
                    ))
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
                .accessibilityIdentifier("saveYourProfile")
            }
            .padding(.horizontal, 22)
            .padding(.vertical, 16)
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
                        SystemEmojiAvatarButton(emoji: model.usingPartnerAvatarDraft ? model.state.partnerSentAvatar : model.profileAvatarDraft, size: 84,
                                                label: "Choose partner avatar", identifier: "partnerProfileAvatar") {
                            model.updatePartnerAvatarDraft($0)
                        }
                        Text("Click to change emoji").font(.caption).foregroundStyle(.secondary)
                        if let emoji = (model.usingPartnerAvatarDraft ? model.state.partnerSentAvatar : model.profileAvatarDraft), !emoji.isEmpty {
                            Button("Remove emoji") {
                                model.removePartnerAvatar()
                            }
                        }
                    }
                    .frame(maxWidth: .infinity)
                    TextField("Name", text: Binding(
                        get: { model.profileNameDraft },
                        set: model.updatePartnerNameDraft
                    ))
                    .textFieldStyle(.roundedBorder)
                    .accessibilityLabel("Name")
                    .accessibilityIdentifier("partnerNameField")
                    Text("Only you see these changes.")
                        .font(.footnote)
                        .foregroundStyle(.secondary)
                }

                Section("Use what your partner chose") {
                    VStack(alignment: .leading, spacing: 4) {
                        Toggle("Their name", isOn: Binding(
                            get: { model.usingPartnerNameDraft },
                            set: model.setUsePartnerName
                        ))
                        .disabled(model.state.partnerSentName == nil)
                        Text(model.state.partnerSentName ?? "Not sent yet")
                            .font(.caption)
                            .foregroundStyle(.secondary)
                    }
                    VStack(alignment: .leading, spacing: 4) {
                        Toggle("Their emoji", isOn: Binding(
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
            .padding(.vertical, 16)
        }
    }
}
