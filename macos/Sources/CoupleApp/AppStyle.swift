import SwiftUI

enum AppPalette {
    static let accent = Color(red: 0.73, green: 0.39, blue: 0.56)
}

enum PanelScreen: Equatable {
    case firstRun, yourCode, enterCode, confirmPair, waiting, codeNotValid
    case namePartner, paired, editPartner, emojiPicker, settings
}
