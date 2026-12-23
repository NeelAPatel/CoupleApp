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
                }
        }
        .frame(minWidth: 500, minHeight: 560)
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
                HStack(spacing: 22) {
                    VStack(spacing: 5) {
                        AvatarButton(emoji: model.state.ownAvatar, size: 54, label: "Edit your profile",
                                     identifier: "settingsYourProfileAvatar") {
                            model.beginYourProfileEdit()
                            path.append(.yourProfile)
                        }
                        Text("You").font(.caption).foregroundStyle(.secondary)
                    }
                    if model.state.isPaired {
                        VStack(spacing: 3) {
                            Image(systemName: "heart")
                                .foregroundStyle(AppPalette.accent)
                                .accessibilityHidden(true)
                            Image(systemName: "arrow.left.arrow.right")
                                .foregroundStyle(.secondary)
                                .accessibilityHidden(true)
                        }
                        .frame(minWidth: 34)
                        VStack(spacing: 5) {
                            AvatarButton(emoji: model.state.avatar, size: 54, label: "Edit partner",
                                         identifier: "settingsPartnerAvatar") {
                                model.beginProfileEdit()
                                path.append(.editPartner)
                            }
                            Text("Partner").font(.caption).foregroundStyle(.secondary)
                        }
                    }
                    Spacer(minLength: 0)
                }
                .frame(maxWidth: .infinity, alignment: .leading)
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
                Picker("Show", selection: $model.menuBarIconOnly) {
                    Text("Avatar only").tag(true)
                    Text("Avatar and message").tag(false)
                }
                .pickerStyle(.menu)
                .accessibilityIdentifier("menuBarShowPicker")
                Stepper(value: $model.menuBarWidthLimit, in: 10...60) {
                    Text("Widest width: \(model.menuBarWidthLimit) characters")
                }
                .accessibilityIdentifier("menuBarWidthStepper")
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
}

private struct YourProfileSettingsView: View {
    @ObservedObject var model: AppModel
    let onClose: () -> Void

    var body: some View {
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
                }
                .frame(maxWidth: .infinity)
                TextField("Name", text: Binding(
                    get: { model.ownProfileNameDraft },
                    set: model.updateOwnProfileName
                ))
                .accessibilityLabel("Name")
                .accessibilityIdentifier("yourProfileNameField")
                Text("Your partner sees this with your next message.")
                    .font(.footnote)
                    .foregroundStyle(.secondary)
            }
            Section {
                HStack {
                    Button("Cancel", action: onClose)
                        .accessibilityIdentifier("cancelYourProfile")
                    Spacer()
                    Button("Save") {
                        model.saveYourProfile()
                        onClose()
                    }
                    .keyboardShortcut(.defaultAction)
                    .accessibilityIdentifier("saveYourProfile")
                }
            }
        }
        .formStyle(.grouped)
    }
}

private struct PartnerProfileSettingsView: View {
    @ObservedObject var model: AppModel
    let onClose: () -> Void

    var body: some View {
        Form {
            if let error = model.actionError {
                Section { Label(error, systemImage: "exclamationmark.circle").foregroundStyle(.red) }
            }
            Section {
                VStack(spacing: 6) {
                    SystemEmojiAvatarButton(emoji: model.profileAvatarDraft ?? model.state.avatar, size: 84,
                                            label: "Choose partner avatar", identifier: "partnerProfileAvatar") {
                        model.updatePartnerAvatarDraft($0)
                    }
                    Text("Click to change emoji").font(.caption).foregroundStyle(.secondary)
                }
                .frame(maxWidth: .infinity)
                TextField("Name", text: Binding(
                    get: { model.profileNameDraft },
                    set: model.updatePartnerNameDraft
                ))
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
                    .disabled(model.state.partnerSentAvatar == nil)
                    Text(model.state.partnerSentAvatar ?? "Not sent yet")
                        .font(.caption)
                        .foregroundStyle(.secondary)
                }
            }

            Section {
                HStack {
                    Button("Cancel", action: onClose)
                        .accessibilityIdentifier("cancelPartnerEdit")
                    Spacer()
                    Button("Save") {
                        model.savePartnerProfile()
                        onClose()
                    }
                    .keyboardShortcut(.defaultAction)
                    .accessibilityIdentifier("savePartnerProfile")
                }
            }
        }
        .formStyle(.grouped)
    }
}
