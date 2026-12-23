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
    @State private var category: EmojiCategory = .all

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
            HStack {
                IconButton(symbol: "chevron.left", help: "Back", label: "Back", identifier: "emojiPickerBack") {
                    model.cancelEmojiPicker()
                }
                ScreenHeading(title: "Choose avatar")
            }
            Picker("Emoji category", selection: $category) {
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
                    .tint(nil as Color?)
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
        }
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
                    Button { model.chooseAvatar(emoji) } label: {
                        Text(emoji).font(.system(size: 23)).frame(width: 34, height: 34)
                    }
                    .buttonStyle(.plain)
                    .help("Choose \(emoji)")
                    .accessibilityLabel("Choose \(emoji) avatar")
                    .accessibilityIdentifier("avatarEmoji-\(emoji)")
                }
            }
        }
    }
}
