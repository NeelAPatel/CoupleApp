import LittleHeartsCore
import SwiftUI

struct AnimationsSettingsView: View {
    @ObservedObject var model: AppModel
    private let columns = [GridItem(.adaptive(minimum: 132, maximum: 170), spacing: 10)]

    var body: some View {
        VStack(alignment: .leading, spacing: 12) {
            Picker("First message of the day", selection: firstAnimation) {
                Text("None").tag(nil as MessageAnimation?)
                ForEach(MessageAnimation.allCases, id: \.self) { style in
                    Text(style.title).tag(Optional(style))
                }
            }
            .pickerStyle(.menu)
            .accessibilityIdentifier("firstDailyAnimationPicker")

            Text("Click a picture to test it. Choose which styles can appear at random.")
                .font(.caption)
                .foregroundStyle(.secondary)

            LazyVGrid(columns: columns, alignment: .leading, spacing: 10) {
                ForEach(MessageAnimation.allCases, id: \.self) { style in
                    AnimationTile(style: style,
                                  included: randomStyle(style),
                                  partnerEmoji: model.state.avatar ?? "") {
                        model.testAnimation(style)
                    }
                }
            }
            .accessibilityIdentifier("animationStyleGrid")
        }
        .padding(.vertical, 4)
    }

    private var firstAnimation: Binding<MessageAnimation?> {
        Binding(
            get: { model.animationSelection.first },
            set: { value in
                var selection = model.animationSelection
                selection.first = value
                model.animationSelection = selection
            }
        )
    }

    private func randomStyle(_ style: MessageAnimation) -> Binding<Bool> {
        Binding(
            get: { model.animationSelection.randomSet.contains(style) },
            set: { included in
                var selection = model.animationSelection
                if included { selection.randomSet.insert(style) }
                else { selection.randomSet.remove(style) }
                model.animationSelection = selection
            }
        )
    }
}

private struct AnimationTile: View {
    let style: MessageAnimation
    @Binding var included: Bool
    let partnerEmoji: String
    let play: () -> Void
    @Environment(\.accessibilityReduceMotion) private var reduceMotion
    @State private var hoveredAt: Date?

    var body: some View {
        VStack(spacing: 3) {
            Button(action: play) {
                VStack(spacing: 4) {
                    Group {
                        if let hoveredAt {
                            TimelineView(.animation(minimumInterval: 1.0 / 60.0, paused: false)) { timeline in
                                let cycle = style.duration + 0.25
                                let elapsed = timeline.date.timeIntervalSince(hoveredAt).truncatingRemainder(dividingBy: cycle)
                                AnimationArtwork(style: style,
                                                 time: min(elapsed, style.duration),
                                                 partnerEmoji: partnerEmoji,
                                                 reduceMotion: reduceMotion,
                                                 anchorY: [.beat, .ripple].contains(style) ? 30 : 6)
                            }
                        } else {
                            AnimationArtwork(style: style, time: style.previewTime,
                                             partnerEmoji: partnerEmoji,
                                             reduceMotion: reduceMotion,
                                             anchorY: [.beat, .ripple].contains(style) ? 30 : 6)
                        }
                    }
                        .frame(height: 78)
                        .frame(maxWidth: .infinity)
                        .background(.quaternary.opacity(0.32), in: RoundedRectangle(cornerRadius: 9))
                        .clipShape(RoundedRectangle(cornerRadius: 9))
                    Text(style.title)
                        .font(.caption.weight(.medium))
                        .lineLimit(1)
                        .minimumScaleFactor(0.8)
                }
                .contentShape(Rectangle())
            }
            .buttonStyle(.plain)
            .help("Test \(style.title)")
            .accessibilityLabel("Test \(style.title)")
            .accessibilityIdentifier("animationTest-\(style.rawValue)")
            .onHover { hovering in
                hoveredAt = hovering ? Date() : nil
            }

            Toggle("Include in random set", isOn: $included)
                .labelsHidden()
                .toggleStyle(.checkbox)
                .help("Include \(style.title) in random animations")
                .accessibilityLabel("Include \(style.title) in random animations")
                .accessibilityIdentifier("animationRandom-\(style.rawValue)")
        }
        .padding(5)
        .frame(maxWidth: .infinity)
        .background(.background, in: RoundedRectangle(cornerRadius: 11))
        .overlay {
            RoundedRectangle(cornerRadius: 11)
                .strokeBorder(.quaternary, lineWidth: 1)
                .allowsHitTesting(false)
        }
    }
}
