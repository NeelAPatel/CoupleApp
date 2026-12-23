import SwiftUI

enum AppPalette {
    static let accent = Color(red: 0.73, green: 0.39, blue: 0.56)
}

enum PanelScreen: Equatable {
    case firstRun, yourCode, enterCode, confirmPair, waiting, codeNotValid
    case namePartner, paired, editPartner, emojiPicker, settings
}

enum PanelBackground: String, CaseIterable, Identifiable {
    case translucent = "Translucent"
    case balanced = "Balanced"
    case solid = "Solid"

    var id: String { rawValue }
}

enum SoftButtonShape: Equatable {
    case roundedRectangle
    case circle
}

protocol PanelCodeInputResponder: AnyObject { }

struct SoftButtonStyle: ButtonStyle {
    var shape: SoftButtonShape = .roundedRectangle
    var cornerRadius: CGFloat = 9

    func makeBody(configuration: Configuration) -> some View {
        SoftButtonStyleBody(configuration: configuration, shape: shape, cornerRadius: cornerRadius)
    }
}

private struct SoftButtonStyleBody: View {
    let configuration: ButtonStyleConfiguration
    let shape: SoftButtonShape
    let cornerRadius: CGFloat
    @Environment(\.accessibilityReduceMotion) private var reduceMotion
    @State private var isHovering = false

    private var backgroundOpacity: Double {
        if configuration.isPressed { return 0.12 }
        return isHovering ? 0.07 : 0
    }

    var body: some View {
        configuration.label
            .background {
                Group {
                    if shape == .circle {
                        Circle().fill(Color.primary.opacity(backgroundOpacity))
                    } else {
                        RoundedRectangle(cornerRadius: cornerRadius).fill(Color.primary.opacity(backgroundOpacity))
                    }
                }
            }
            .scaleEffect(configuration.isPressed && !reduceMotion ? 0.96 : 1)
            .animation(.easeOut(duration: 0.12), value: isHovering)
            .animation(reduceMotion ? nil : .spring(duration: 0.18, bounce: 0.12), value: configuration.isPressed)
            .onHover { isHovering = $0 }
    }
}
