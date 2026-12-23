import AppKit
import LittleHeartsCore
import SwiftUI

struct SettingsView: View {
    @ObservedObject var model: AppModel
    @State private var showUnlinkConfirmation = false

    var body: some View {
        VStack(spacing: 8) {
            HStack {
                IconButton(symbol: "chevron.left", help: "Back to messages", label: "Back to messages", identifier: "settingsBack") {
                    model.screen = model.state.isPaired ? .paired : .firstRun
                }
                ScreenHeading(title: "Settings")
                Spacer()
            }
            Form {
                Section("Partner") {
                    HStack {
                        Text(model.state.partnerName)
                        Spacer()
                        Button("Edit…") { model.beginProfileEdit(from: .settings) }
                            .accessibilityIdentifier("editPartnerSettings")
                    }
                }
                Section("You") {
                    LabeledContent("Your avatar") {
                        Button(model.state.ownAvatar ?? "Choose…") { model.showEmojiPicker() }
                            .accessibilityIdentifier("chooseOwnAvatarSettings")
                    }
                }
                Section("Appearance") {
                    Picker("Menu bar with no message", selection: $model.menuBarIconOnly) {
                        Text("Partner's name").tag(false)
                        Text("Icon only").tag(true)
                    }
                    .pickerStyle(.menu)
                    .accessibilityIdentifier("menuBarPicker")
                    Picker("Panel background", selection: $model.panelBackground) {
                        ForEach(PanelBackground.allCases) { background in
                            Text(background.rawValue).tag(background)
                        }
                    }
                    .pickerStyle(.menu)
                    .accessibilityIdentifier("panelBackgroundPicker")
                    Picker("Theme", selection: Binding(get: { model.state.theme }, set: model.setTheme)) {
                        ForEach(AppTheme.allCases, id: \.self) { theme in Text(theme.rawValue).tag(theme) }
                    }
                    .pickerStyle(.segmented)
                    .accessibilityIdentifier("themePicker")
                    Picker("Clear partner message", selection: Binding(get: { model.state.autoClearHours }, set: model.setAutoClear)) {
                        Text("Never").tag(0)
                        Text("After 1 hour").tag(1)
                        Text("After 8 hours").tag(8)
                        Text("After 24 hours").tag(24)
                    }
                    .pickerStyle(.menu)
                    .accessibilityIdentifier("autoClearPicker")
                }
                Section("App") {
                    Toggle("Show in Dock", isOn: $model.showInDock)
                        .accessibilityIdentifier("showInDockToggle")
                    if let supportId = model.state.supportId {
                        LabeledContent("Support ID") {
                            Text(Client.formattedSupportId(supportId)).textSelection(.enabled)
                        }
                        .accessibilityIdentifier("supportId")
                    }
                    Toggle("Start at Login", isOn: Binding(get: { model.startsAtLogin }, set: model.setStartsAtLogin))
                        .accessibilityIdentifier("startAtLoginToggle")
                    Button("Send log…", action: model.exportLog)
                        .accessibilityIdentifier("sendLog")
                    Button("Unlink partner…", role: .destructive) { showUnlinkConfirmation = true }
                        .accessibilityIdentifier("unlinkPartner")
                    Button("Quit Little Hearts") { NSApp.terminate(nil) }
                        .accessibilityIdentifier("quitApp")
                }
            }
            .formStyle(.grouped)
            .scrollContentBackground(.hidden)
            .frame(maxHeight: 570)
            .accessibilityIdentifier("settingsForm")
        }
        .alert("Unlink partner?", isPresented: $showUnlinkConfirmation) {
            Button("Cancel", role: .cancel) { }
                .accessibilityIdentifier("cancelUnlinkSettings")
            Button("Unlink", role: .destructive) { model.unlink() }
                .accessibilityIdentifier("confirmUnlinkSettings")
        } message: {
            Text("This can't be undone. You'll need to pair again.")
        }
    }
}
