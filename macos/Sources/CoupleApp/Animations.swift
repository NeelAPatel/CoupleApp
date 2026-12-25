import AppKit
import LittleHeartsCore
import SwiftUI

extension MessageAnimation {
    var title: String {
        switch self {
        case .hearts: "2–3 hearts"
        case .letter: "Love letter"
        case .spray: "Heart spray"
        case .confetti: "Confetti rain"
        case .peek: "Partner peeks"
        case .beat: "Heartbeat"
        case .land: "Landing heart"
        case .ripple: "Ripple"
        case .draw: "Drawn heart"
        }
    }

    var duration: TimeInterval {
        switch self {
        case .hearts, .letter, .confetti, .peek: 1.6
        case .spray, .land: 1.4
        case .beat: 1.2
        case .ripple: 1.3
        case .draw: 1.5
        }
    }

    var previewTime: TimeInterval {
        switch self {
        case .hearts: 0.72
        case .letter: 0.94
        case .spray: 0.82
        case .confetti: 0.88
        case .peek: 0.82
        case .beat: 0.28
        case .land: 0.76
        case .ripple: 0.54
        case .draw: 0.62
        }
    }
}

/// The same renderer is used for the live overlay and the still pictures in Settings.
struct AnimationArtwork: View {
    let style: MessageAnimation
    let time: TimeInterval
    var partnerEmoji = ""
    var reduceMotion = false
    /// Menu bar item centre and menu bar bottom edge, in canvas points from the top.
    var anchorY: Double = 6
    var barBottom: Double = 4
    /// The menu bar item's own picture, beaten by Heartbeat.
    var avatarImage: NSImage?
    /// Landing heart stays put when it turns into the avatar-only badge.
    var keepsLandedHeart = false
    var isPreview = false

    // Conservative bounds relative to the anchor, covering the entire animation.
    private var previewBounds: CGRect {
        if reduceMotion { return CGRect(x: -12, y: 14, width: 24, height: 25) }
        switch style {
        case .hearts: return CGRect(x: -30, y: 0, width: 60, height: 80)
        case .letter: return CGRect(x: -45, y: -4, width: 90, height: 80)
        case .spray: return CGRect(x: -102, y: 0, width: 204, height: 131)
        case .confetti: return CGRect(x: -88, y: -7, width: 176, height: 118)
        case .peek: return CGRect(x: -40, y: -2, width: 80, height: 68)
        case .beat: return CGRect(x: -26, y: -26, width: 52, height: 52)
        case .land: return CGRect(x: -28, y: -4, width: 56, height: 66)
        case .ripple: return CGRect(x: -49, y: -49, width: 98, height: 98)
        case .draw: return CGRect(x: -26, y: 14, width: 52, height: 45)
        }
    }

    private let pink = Color(red: 1, green: 0.31, blue: 0.49)
    private let softPink = Color(red: 1, green: 0.62, blue: 0.73)
    private let confetti = [
        Color(red: 1, green: 0.36, blue: 0.54), Color(red: 1, green: 0.62, blue: 0.73),
        Color(red: 1, green: 0.82, blue: 0.40), Color(red: 0.55, green: 0.77, blue: 1),
        Color(red: 0.72, green: 0.58, blue: 0.96), Color(red: 0.49, green: 0.88, blue: 0.71),
    ]

    var body: some View {
        Canvas { context, size in
            var context = context
            var size = size
            var anchorY = anchorY
            var barBottom = barBottom
            if isPreview {
                let bounds = previewBounds
                let scale = min(1, size.width / bounds.width, size.height / bounds.height)
                context.translateBy(
                    x: (size.width - bounds.width * scale) / 2,
                    y: (size.height - bounds.height * scale) / 2)
                context.scaleBy(x: scale, y: scale)
                size = bounds.size
                anchorY = -bounds.minY
                barBottom = anchorY - 2
            }
            let anchor = CGPoint(x: size.width / 2, y: anchorY)
            if reduceMotion {
                let fade = min(segment(time, 0, 0.3), 1 - segment(time, 1.2, 1.6))
                drawHeart(context, x: anchor.x, y: anchor.y + 26, size: 17, alpha: fade, color: pink)
                return
            }

            switch style {
            case .hearts: drawHearts(context, anchor: anchor)
            case .letter: drawLetter(context, anchor: anchor)
            case .spray: drawSpray(context, anchor: anchor)
            case .confetti: drawConfetti(context, size: size, anchor: anchor, barBottom: barBottom)
            case .peek: drawPeek(context, size: size, anchor: anchor, barBottom: barBottom)
            case .beat: drawBeat(context, anchor: anchor)
            case .land: drawLanding(context, anchor: anchor)
            case .ripple: drawRipple(context, size: size, anchor: anchor)
            case .draw: drawDrawnHeart(context, anchor: anchor)
            }
        }
        .accessibilityHidden(true)
    }

    private func drawHearts(_ context: GraphicsContext, anchor: CGPoint) {
        let items: [(Double, Double, Double, Double)] = [(0, -12, 15, 0), (0.18, 10, 11, 1.9), (0.36, -1, 13, 3.6)]
        for (delay, offset, size, phase) in items {
            let k = segment(time, delay, delay + 1.2)
            guard k > 0 else { continue }
            let y = anchor.y + 8 + easeOut(k) * 62
            let x = anchor.x + offset * easeOut(k) + sin(k * 5 + phase) * 5
            drawHeart(
                context, x: x, y: y, size: size * back(segment(k, 0, 0.28)),
                alpha: 1 - segment(k, 0.68, 1), rotation: sin(k * 5 + phase) * 0.18, color: pink)
        }
    }

    private func drawSpray(_ context: GraphicsContext, anchor: CGPoint) {
        for index in 0..<18 {
            let (a, b, c, d, e5) = seeded(index)
            let start = e5 * 0.12
            let k = segment(time, start, 1.1 + d * 0.3)
            guard k > 0 else { continue }
            let angle = Double.pi * (0.15 + 0.7 * a)
            let velocity = 38 + b * 52
            let e = easeOut(k)
            drawHeart(
                context,
                x: anchor.x + cos(angle) * velocity * e * 1.25,
                y: anchor.y + 8 + sin(angle) * velocity * e + 34 * k * k,
                size: (6 + c * 9) * back(segment(k, 0, 0.22)),
                alpha: 1 - segment(k, 0.6, 1), rotation: (d - 0.5) * 1.4 * k,
                color: c > 0.6 ? softPink : pink)
        }
    }

    private func drawConfetti(_ context: GraphicsContext, size: CGSize, anchor: CGPoint, barBottom: Double) {
        for index in 0..<46 {
            let (a, b, c, d, e) = seeded(index)
            let k = segment(time, a * 0.45, a * 0.45 + 1.15)
            guard k > 0, k < 1 else { continue }
            let x = anchor.x + (b - 0.5) * min(150, size.width * 0.9) + sin(k * 7 + c * 6) * 7
            let y = barBottom + k * (62 + d * 48)
            var layer = context
            layer.translateBy(x: x, y: y)
            layer.rotate(by: .radians(k * 9 * (e - 0.5) + c * 3))
            layer.scaleBy(x: 1, y: abs(cos(k * 11 + c * 6)) * 0.85 + 0.15)
            layer.opacity = min(segment(k, 0, 0.12), 1 - segment(k, 0.65, 1))
            layer.fill(
                Path(CGRect(x: -2.5, y: -4, width: 5, height: 8)), with: .color(confetti[index % confetti.count]))
        }
    }

    private func drawLetter(_ context: GraphicsContext, anchor: CGPoint) {
        let drop = back(segment(time, 0, 0.28))
        let y = anchor.y + 4 + drop * 40
        let open = easeInOut(segment(time, 0.28, 0.52))
        let gone = easeInOut(segment(time, 0.72, 1))
        let alpha = min(segment(time, 0, 0.1), 1 - gone)
        let rise = back(segment(time, 0.45, 0.8))
        let pop = segment(time, 1.2, 1.55)
        let heartY = y - 4 - rise * 8 + gone * 6

        drawEnvelope(
            context, x: anchor.x, y: y + gone * 14, scale: 0.4 + 0.6 * drop,
            alpha: alpha, open: open, foldedFront: false)
        if pop <= 0 {
            drawHeart(context, x: anchor.x, y: heartY, size: 26 * rise, color: pink)
        }
        drawEnvelope(
            context, x: anchor.x, y: y + gone * 14, scale: 0.4 + 0.6 * drop,
            alpha: alpha, open: open, foldedFront: true)
        if pop > 0, pop < 1 {
            drawHeart(context, x: anchor.x, y: heartY, size: 26 * (1 + pop * 0.55), alpha: 1 - pop, color: pink)
            for index in 0..<8 {
                let angle = Double(index) * .pi / 4 + 0.4
                let distance = 14 + easeOut(pop) * 22
                drawHeart(
                    context, x: anchor.x + cos(angle) * distance, y: heartY + sin(angle) * distance,
                    size: 6 * (1 - pop * 0.5), alpha: 1 - pop, rotation: angle + 1.57,
                    color: index.isMultiple(of: 2) ? confetti[2] : softPink)
            }
        }
    }

    private func drawBeat(_ context: GraphicsContext, anchor: CGPoint) {
        func thump(_ start: Double) -> Double { sin(.pi * segment(time, start, start + 0.28)) }
        let scale = 1 + 0.38 * max(thump(0), thump(0.3) * 0.7, thump(0.62), thump(0.92) * 0.7)
        var avatar = context
        avatar.translateBy(x: anchor.x, y: anchor.y)
        avatar.scaleBy(x: scale, y: scale)
        let rect = CGRect(x: -9.5, y: -9.5, width: 19, height: 19)
        if let avatarImage {
            avatar.draw(Image(nsImage: avatarImage), in: rect)
        } else {
            avatar.fill(Path(ellipseIn: rect), with: .color(softPink.opacity(0.35)))
            if partnerEmoji.isEmpty, let image = defaultAvatarImage() {
                avatar.draw(Image(nsImage: image), in: rect.insetBy(dx: 3, dy: 3))
            } else {
                avatar.draw(Text(partnerEmoji == "heart" ? "❤️" : partnerEmoji).font(.system(size: 11)), at: .zero)
            }
        }
        for delay in [0.0, 0.62] {
            let k = segment(time, delay, delay + 0.55)
            guard k > 0, k < 1 else { continue }
            strokeCircle(
                context, center: anchor, radius: 10 + easeOut(k) * 14,
                alpha: (1 - k) * 0.8, width: 2, color: pink)
        }
    }

    private func drawLanding(_ context: GraphicsContext, anchor: CGPoint) {
        let a = segment(time, 0, 0.45)
        let b = easeInOut(segment(time, 0.55, 1.1))
        let x = (1 - b) * (anchor.x - 6 * (1 - a)) + b * (anchor.x + 8)
        let y = (1 - b) * (anchor.y + 10 + easeOut(a) * 40) + b * (anchor.y + 7) - sin(b * .pi) * 6
        let size = 20 * back(a) * (1 - b) + 9 * b
        let squash = sin(.pi * segment(time, 1.1, 1.35))
        drawHeart(
            context, x: x, y: y, size: size * (1 + squash * 0.7),
            alpha: min(segment(time, 0, 0.1), keepsLandedHeart ? 1 : 1 - segment(time, 1.15, 1.4)),
            rotation: sin(segment(time, 0.45, 0.9) * 9) * 0.2 * (1 - b), color: pink)
    }

    private func drawRipple(_ context: GraphicsContext, size: CGSize, anchor: CGPoint) {
        var clipped = context
        clipped.clip(to: Path(CGRect(origin: .zero, size: size)))
        for (index, delay) in [0.0, 0.18, 0.36].enumerated() {
            let k = segment(time, delay, delay + 0.9)
            guard k > 0, k < 1 else { continue }
            strokeCircle(
                clipped, center: anchor, radius: 9 + easeOut(k) * 38,
                alpha: (1 - k) * (0.85 - Double(index) * 0.2), width: 2.5 - k * 1.5, color: pink)
        }
    }

    private func drawPeek(_ context: GraphicsContext, size: CGSize, anchor: CGPoint, barBottom: Double) {
        let k = back(segment(time, 0, 0.35)) * (1 - easeInOut(segment(time, 1.2, 1.55)))
        let y = barBottom - 18 + k * 42
        let tilt = sin(segment(time, 0.35, 0.95) * .pi * 2) * 0.25
        var layer = context
        layer.clip(to: Path(CGRect(x: 0, y: barBottom, width: size.width, height: max(0, size.height - barBottom))))
        layer.translateBy(x: anchor.x, y: y)
        layer.rotate(by: .radians(tilt))
        var disc = layer
        disc.addFilter(.shadow(color: .black.opacity(0.25), radius: 3, x: 0, y: 2))
        disc.fill(
            Path(ellipseIn: CGRect(x: -15, y: -15, width: 30, height: 30)),
            with: .color(Color(red: 1, green: 0.85, blue: 0.89)))
        let emoji = partnerEmoji == "heart" ? "❤️" : partnerEmoji
        if emoji.isEmpty, let image = defaultAvatarImage() {
            layer.draw(Image(nsImage: image), in: CGRect(x: -10, y: -10, width: 20, height: 20))
        } else {
            layer.draw(Text(emoji).font(.system(size: 20)), at: CGPoint(x: 0, y: 1))
        }
        let heartProgress = segment(time, 0.6, 1.3)
        if heartProgress > 0 {
            drawHeart(
                context, x: anchor.x + 19 + heartProgress * 8,
                y: y + 8 + heartProgress * 10,
                size: 12 * back(segment(heartProgress, 0, 0.35)),
                alpha: 1 - segment(heartProgress, 0.6, 1), rotation: 0.25, color: pink)
        }
    }

    private func drawDrawnHeart(_ context: GraphicsContext, anchor: CGPoint) {
        let progress = easeInOut(segment(time, 0, 0.75))
        let alpha = 1 - segment(time, 1.1, 1.5)
        let size = 1 + 0.14 * sin(.pi * segment(time, 0.75, 1.05))
        var layer = context
        layer.translateBy(x: anchor.x, y: anchor.y + 38)
        layer.scaleBy(x: 1.6 * size, y: 1.6 * size)
        layer.opacity = alpha
        let points = drawnHeartPoints()
        let length = zip(points, points.dropFirst()).reduce(0) { $0 + hypot($1.1.x - $1.0.x, $1.1.y - $1.0.y) }
        var full = Path()
        full.addLines(points)
        guard progress > 0 else { return }
        let partial = full.trimmedPath(from: 0, to: min(1, progress * 76 / length))
        layer.stroke(
            partial, with: .color(Color(red: 1, green: 0.23, blue: 0.42)),
            style: StrokeStyle(lineWidth: 2.4, lineCap: .round, lineJoin: .round))
    }

    private func drawEnvelope(
        _ context: GraphicsContext, x: Double, y: Double, scale: Double,
        alpha: Double, open: Double, foldedFront: Bool
    ) {
        var layer = context
        layer.translateBy(x: x, y: y)
        layer.scaleBy(x: scale, y: scale)
        layer.opacity = alpha
        let paper = Color(red: 1, green: 0.965, blue: 0.94)
        let edge = Color(red: 0.90, green: 0.54, blue: 0.66)
        // The front is only the pocket, with a V-shaped mouth, so the heart shows as it comes out.
        var body = Path()
        if foldedFront {
            body.move(to: CGPoint(x: -17, y: -10))
            body.addLine(to: CGPoint(x: 0, y: 4))
            body.addLine(to: CGPoint(x: 17, y: -10))
            body.addLine(to: CGPoint(x: 17, y: 13))
            body.addLine(to: CGPoint(x: -17, y: 13))
            body.closeSubpath()
        } else {
            body.addRect(CGRect(x: -17, y: -10, width: 34, height: 23))
        }
        layer.fill(body, with: .color(paper))
        layer.stroke(body, with: .color(edge), style: StrokeStyle(lineWidth: 1.2, lineJoin: .round))
        // The flap is behind the heart once open, and in front while closed.
        guard foldedFront == (open <= 0.5) else { return }
        var flap = Path()
        flap.move(to: CGPoint(x: -17, y: -10))
        flap.addLine(to: CGPoint(x: 0, y: -10 + 14 * (1 - 2 * open)))
        flap.addLine(to: CGPoint(x: 17, y: -10))
        flap.closeSubpath()
        layer.fill(flap, with: .color(paper))
        layer.stroke(flap, with: .color(edge), style: StrokeStyle(lineWidth: 1.2, lineJoin: .round))
        if foldedFront && open <= 0 {
            drawHeart(layer, x: 0, y: 3, size: 9, alpha: alpha, color: pink)
        }
    }

    private func drawHeart(
        _ context: GraphicsContext, x: Double, y: Double, size: Double,
        alpha: Double = 1, rotation: Double = 0, color: Color
    ) {
        guard alpha > 0, size > 0 else { return }
        var layer = context
        layer.translateBy(x: x, y: y)
        layer.rotate(by: .radians(rotation))
        layer.scaleBy(x: size / 20, y: size / 20)
        layer.opacity = alpha
        layer.fill(heartPath(), with: .color(color))
        layer.opacity = alpha * 0.55
        let shine = Path(ellipseIn: CGRect(x: -2.2, y: -1.4, width: 4.4, height: 2.8))
            .applying(CGAffineTransform(rotationAngle: -0.6))
            .applying(CGAffineTransform(translationX: -4.5, y: -5))
        layer.fill(shine, with: .color(.white))
    }

    private func strokeCircle(
        _ context: GraphicsContext, center: CGPoint, radius: Double,
        alpha: Double, width: Double, color: Color
    ) {
        guard alpha > 0, radius > 0 else { return }
        var layer = context
        layer.opacity = alpha
        layer.stroke(
            Path(
                ellipseIn: CGRect(
                    x: center.x - radius, y: center.y - radius,
                    width: radius * 2, height: radius * 2)),
            with: .color(color), lineWidth: width)
    }

    private func heartPath() -> Path {
        Path { path in
            path.move(to: CGPoint(x: 0, y: 8))
            path.addCurve(to: CGPoint(x: -4, y: -9), control1: CGPoint(x: -13, y: -1), control2: CGPoint(x: -9, y: -11))
            path.addCurve(to: CGPoint(x: 0, y: -4), control1: CGPoint(x: -1, y: -8), control2: CGPoint(x: 0, y: -6))
            path.addCurve(to: CGPoint(x: 4, y: -9), control1: CGPoint(x: 0, y: -6), control2: CGPoint(x: 1, y: -8))
            path.addCurve(to: CGPoint(x: 0, y: 8), control1: CGPoint(x: 9, y: -11), control2: CGPoint(x: 13, y: -1))
            path.closeSubpath()
        }
    }

    private func drawnHeartPoints() -> [CGPoint] {
        let segments: [(CGPoint, CGPoint, CGPoint, CGPoint)] = [
            (CGPoint(x: 0, y: -4), CGPoint(x: 0, y: -6), CGPoint(x: -1, y: -8), CGPoint(x: -4, y: -9)),
            (CGPoint(x: -4, y: -9), CGPoint(x: -9, y: -11), CGPoint(x: -13, y: -1), CGPoint(x: 0, y: 8)),
            (CGPoint(x: 0, y: 8), CGPoint(x: 13, y: -1), CGPoint(x: 9, y: -11), CGPoint(x: 4, y: -9)),
            (CGPoint(x: 4, y: -9), CGPoint(x: 1, y: -8), CGPoint(x: 0, y: -6), CGPoint(x: 0, y: -4)),
        ]
        var points = [segments[0].0]
        for (start, firstControl, secondControl, end) in segments {
            for step in 1...20 {
                let t = CGFloat(step) / 20
                let one = 1 - t
                points.append(
                    CGPoint(
                        x: one * one * one * start.x + 3 * one * one * t * firstControl.x
                            + 3 * one * t * t * secondControl.x + t * t * t * end.x,
                        y: one * one * one * start.y + 3 * one * one * t * firstControl.y
                            + 3 * one * t * t * secondControl.y + t * t * t * end.y
                    ))
            }
        }
        return points
    }

    private func segment(_ value: Double, _ start: Double, _ end: Double) -> Double {
        guard end > start else { return value >= end ? 1 : 0 }
        return min(1, max(0, (value - start) / (end - start)))
    }

    private func easeOut(_ value: Double) -> Double { 1 - pow(1 - value, 3) }
    private func easeInOut(_ value: Double) -> Double {
        value < 0.5 ? 4 * value * value * value : 1 - pow(-2 * value + 2, 3) / 2
    }
    private func back(_ value: Double) -> Double { 1 + 2.7 * pow(value - 1, 3) + 1.7 * pow(value - 1, 2) }
    /// Five numbers for one particle, from the demo's generator (seed 7).
    private func seeded(_ index: Int) -> (Double, Double, Double, Double, Double) {
        var state = 7
        var values: [Double] = []
        for step in 0..<(index * 5 + 5) {
            state = state * 16807 % 2_147_483_647
            if step >= index * 5 { values.append(Double(state) / 2_147_483_647) }
        }
        return (values[0], values[1], values[2], values[3], values[4])
    }
}

@MainActor
private final class AnimationPlayback: ObservableObject {
    @Published var style: MessageAnimation = .hearts
    @Published var partnerEmoji = ""
    @Published var startedAt = Date()
    @Published var isPlaying = false
    @Published var barBottom: Double = 26
    @Published var avatarImage: NSImage?
    @Published var keepsLandedHeart = false
}

@MainActor
private struct AnimationOverlayView: View {
    @ObservedObject var playback: AnimationPlayback
    @Environment(\.accessibilityReduceMotion) private var reduceMotion

    var body: some View {
        TimelineView(.animation(minimumInterval: 1.0 / 60.0, paused: !playback.isPlaying)) { timeline in
            AnimationArtwork(
                style: playback.style,
                time: timeline.date.timeIntervalSince(playback.startedAt),
                partnerEmoji: playback.partnerEmoji, reduceMotion: reduceMotion,
                anchorY: AnimationOverlayController.anchorY,
                barBottom: playback.barBottom, avatarImage: playback.avatarImage,
                keepsLandedHeart: playback.keepsLandedHeart)
        }
        .frame(width: 320, height: 250)
        .background(.clear)
        .accessibilityHidden(true)
    }
}

@MainActor
private final class AnimationPanel: NSPanel {
    // The panel covers the menu bar, so hearts can start at and land on the item.
    override func constrainFrameRect(_ frameRect: NSRect, to screen: NSScreen?) -> NSRect { frameRect }
    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }
}

/// Creates the transparent click-through panel only while a message or Settings test plays.
@MainActor
final class AnimationOverlayController {
    static let anchorY: Double = 14

    var onFinish: (() -> Void)?

    private let playback = AnimationPlayback()
    private var panel: AnimationPanel?
    private var finishToken = UUID()
    private var finishWorkItem: DispatchWorkItem?
    private weak var beatingButton: NSStatusBarButton?
    private var playbackIsIncomingMessage = false

    @discardableResult
    func play(
        _ style: MessageAnimation, partnerEmoji: String?, below statusButton: NSStatusBarButton,
        isIncomingMessage: Bool, keepsLandedHeart: Bool = false
    ) -> Bool {
        if playback.isPlaying { finish() }
        let buttonRect = statusButton.convert(statusButton.bounds, to: nil)
        guard let statusWindow = statusButton.window else { return false }
        let screenRect = statusWindow.convertToScreen(buttonRect)
        guard let screen = statusWindow.screen, screen.frame.intersects(screenRect) else { return false }

        let panel = panel ?? makePanel()
        self.panel = panel
        let size = NSSize(width: 320, height: 250)
        // Centre on the avatar, which sits left of the middle when message text is shown.
        let image =
            (statusButton.cell as? NSButtonCell)?.imageRect(forBounds: statusButton.bounds) ?? statusButton.bounds
        let avatarX = screenRect.minX + image.midX
        playback.barBottom = Self.anchorY + screenRect.height / 2
        panel.setFrame(
            NSRect(
                x: avatarX - size.width / 2,
                y: screenRect.midY + Self.anchorY - size.height,
                width: size.width, height: size.height), display: false)
        playback.style = style
        playback.partnerEmoji = partnerEmoji ?? ""
        playback.startedAt = Date()
        playback.isPlaying = true
        playback.keepsLandedHeart = keepsLandedHeart
        playbackIsIncomingMessage = isIncomingMessage
        panel.orderFront(nil)
        if style == .beat {
            beatingButton = statusButton
            takeOverAvatar(of: statusButton)
        }

        let token = UUID()
        finishToken = token
        let workItem = DispatchWorkItem { [weak self] in
            guard let self, self.finishToken == token else { return }
            self.finishWorkItem = nil
            self.finish()
        }
        finishWorkItem = workItem
        DispatchQueue.main.asyncAfter(deadline: .now() + style.duration, execute: workItem)
        return true
    }

    func close() { finish() }

    func closeIncomingMessageAnimation() {
        if playbackIsIncomingMessage { finish() }
    }

    private func makePanel() -> AnimationPanel {
        let panel = AnimationPanel(
            contentRect: NSRect(x: 0, y: 0, width: 320, height: 250),
            styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        panel.isReleasedWhenClosed = false
        panel.isOpaque = false
        panel.backgroundColor = .clear
        panel.hasShadow = false
        panel.ignoresMouseEvents = true
        panel.hidesOnDeactivate = false
        panel.level = .statusBar
        panel.animationBehavior = .none
        panel.collectionBehavior = [.canJoinAllSpaces]
        panel.contentViewController = NSHostingController(rootView: AnimationOverlayView(playback: playback))
        return panel
    }

    /// While Heartbeat plays, the overlay draws the avatar and the item keeps only its space.
    /// Call again whenever the item's picture is redrawn.
    func takeOverAvatar(of button: NSStatusBarButton) {
        guard playback.isPlaying, playback.style == .beat, !NSWorkspace.shared.accessibilityDisplayShouldReduceMotion,
            let image = button.image
        else { return }
        playback.avatarImage = image
        button.image = NSImage(size: image.size)
    }

    private func finish() {
        finishWorkItem?.cancel()
        finishWorkItem = nil
        playback.isPlaying = false
        if let avatar = playback.avatarImage { beatingButton?.image = avatar }
        playback.avatarImage = nil
        beatingButton = nil
        panel?.close()
        panel = nil
        playbackIsIncomingMessage = false
        onFinish?()
    }
}
