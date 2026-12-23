import SwiftUI

private enum EmojiCategory: String, CaseIterable, Identifiable {
    case all = "All", smileys = "Smileys", nature = "Nature", food = "Food", activities = "Activities", travel = "Travel", symbols = "Symbols"
    var id: String { rawValue }
    var symbol: String {
        switch self {
        case .all: "square.grid.2x2"
        case .smileys: "face.smiling"
        case .nature: "leaf"
        case .food: "fork.knife"
        case .activities: "gamecontroller"
        case .travel: "car"
        case .symbols: "heart"
        }
    }
}

struct EmojiPickerView: View {
    @ObservedObject var model: AppModel

    private let columns = Array(repeating: GridItem(.flexible(), spacing: 2), count: 8)
    private let emojiGroups: [(EmojiCategory, [String])] = [
        (.smileys, ["😀","😃","😄","😁","😆","😅","😂","🤣","🥹","😊","😇","🙂","🙃","😉","😍","🥰","😘","😗","😚","😋","😛","🤗","🤔","🥺","😭","😴","😎","🤩","😌","😏","🤭","🫶"]),
        (.nature, ["🐻","🐼","🐨","🐰","🐱","🐶","🦊","🐸","🐢","🦋","🐝","🐞","🦄","🐙","🐬","🐳","🦦","🐧","🦉","🦩","🌷","🌹","🌻","🌼","🌸","💐","🌱","🍀","🌈","🌙","⭐️","☀️"]),
        (.food, ["🍓","🍒","🍑","🍎","🍉","🍇","🍊","🍋","🥑","🍰","🧁","🍪","🍫","🍯","☕️","🧋","🍵","🍿","🥐","🍜","🍕","🍦","🍡","🍭"]),
        (.activities, ["🎨","🎵","🎶","🎸","🎹","🎤","🎬","📚","🧸","🎁","🎈","🪁","🎠","🧩","🎮","⚽️","🏖️","🪴","🧶","💌"]),
        (.travel, ["🏡","🏠","🏕️","🏖️","🏔️","🌅","🌄","🌃","🚲","🚗","🚂","🚀","🛶","⛵️","✈️","🌍","🗺️","🗼","🏰","⛲️"]),
        (.symbols, ["❤️","🩷","🧡","💛","💚","💙","💜","🤍","🖤","🤎","💖","💗","💓","💕","💞","💘","💝","💟","❣️","💌","✨","💫","💐","☮️"])
    ]

    var body: some View {
        VStack(alignment: .leading, spacing: 12) {
            HStack(alignment: .top) {
                IconButton(symbol: "chevron.left", help: "Back", label: "Back", identifier: "emojiPickerBack") {
                    model.cancelEmojiPicker()
                }
                VStack(alignment: .leading, spacing: 5) {
                    ScreenHeading(title: model.avatarPickerTitle)
                    HStack(spacing: 8) {
                        Text(model.avatarPickerPreview ?? "")
                            .font(.system(size: 46))
                            .frame(width: 68, height: 68)
                            .background(AppPalette.accent.opacity(0.16), in: Circle())
                            .overlay(Circle().stroke(Color.primary.opacity(0.08), lineWidth: 1))
                            .accessibilityLabel("Selected avatar")
                            .accessibilityIdentifier("selectedAvatarPreview")
                        Text(model.selectedAvatarDraft == nil ? "Pick an emoji below" : "Selected avatar")
                            .font(.caption)
                            .foregroundStyle(.secondary)
                    }
                }
            }
            Picker("Emoji category", selection: Binding(
                get: { EmojiCategory(rawValue: model.avatarCategory) ?? .all },
                set: {
                    model.avatarCategory = $0.rawValue
                    model.avatarScrollOffset = 0
                }
            )) {
                ForEach(EmojiCategory.allCases) { item in
                    Image(systemName: item.symbol).accessibilityLabel(item.rawValue).help(item.rawValue).tag(item)
                }
            }
            .pickerStyle(.segmented)
            .labelsHidden()
            .accessibilityIdentifier("emojiCategoryPicker")

            HStack(spacing: 8) {
                TextField("Paste or type one emoji", text: $model.customAvatarDraft)
                    .textFieldStyle(.roundedBorder)
                    .accessibilityLabel("Type or paste an avatar emoji")
                    .accessibilityIdentifier("customAvatarField")
                Button("Use emoji", action: model.chooseCustomAvatar)
                    .buttonStyle(.glass)
                    .accessibilityIdentifier("useCustomAvatar")
            }

            ScrollView(.vertical) {
                VStack(alignment: .leading, spacing: 11) {
                    if category == .all && !model.state.recentEmoji.isEmpty {
                        emojiSection("Recent", emojis: model.state.recentEmoji)
                    }
                    ForEach(visibleGroups, id: \.0.id) { group in
                        emojiSection(group.0.rawValue, emojis: group.1)
                    }
                }
                .padding(.vertical, 3)
            }
            .frame(height: 300)
            .modifier(RememberScroll(offset: $model.avatarScrollOffset))
            .id(model.avatarCategory)

            HStack {
                Button("Cancel", action: model.cancelEmojiPicker)
                    .buttonStyle(.glass)
                    .accessibilityIdentifier("cancelAvatarSelection")
                Spacer()
                Button("Save", action: model.saveSelectedAvatar)
                    .buttonStyle(.glassProminent)
                    .tint(AppPalette.accent)
                    .keyboardShortcut(.defaultAction)
                    .disabled(!model.canSaveAvatarSelection)
                    .accessibilityIdentifier("saveAvatarSelection")
            }
        }
    }

    private var category: EmojiCategory {
        EmojiCategory(rawValue: model.avatarCategory) ?? .all
    }

    private var visibleGroups: [(EmojiCategory, [String])] {
        category == .all ? emojiGroups : emojiGroups.filter { $0.0 == category }
    }

    @ViewBuilder
    private func emojiSection(_ title: String, emojis: [String]) -> some View {
        VStack(alignment: .leading, spacing: 5) {
            Text(title).font(.caption.weight(.medium)).foregroundStyle(.secondary)
            LazyVGrid(columns: columns, spacing: 3) {
                ForEach(Array(emojis.enumerated()), id: \.offset) { _, emoji in
                    let isSelected = model.selectedAvatarDraft == emoji
                    Button { model.chooseAvatar(emoji) } label: {
                        Text(emoji)
                            .font(.system(size: 23))
                            .frame(width: 34, height: 34)
                            .background(isSelected ? AppPalette.accent.opacity(0.2) : .clear, in: RoundedRectangle(cornerRadius: 8))
                            .overlay {
                                if isSelected {
                                    RoundedRectangle(cornerRadius: 8).stroke(AppPalette.accent, lineWidth: 1.5)
                                }
                            }
                    }
                    .buttonStyle(SoftButtonStyle(cornerRadius: 8))
                    .help("Choose \(emoji)")
                    .accessibilityLabel("Choose \(emoji) avatar")
                    .accessibilityAddTraits(isSelected ? .isSelected : [])
                    .accessibilityIdentifier("avatarEmoji-\(emoji)")
                }
            }
        }
    }
}
