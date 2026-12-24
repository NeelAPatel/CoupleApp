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
    var partnerEmoji = "❤️"
    var reduceMotion = false
    /// Menu bar item centre and menu bar bottom edge, in canvas points from the top.
    var anchorY: Double = 6
    var barBottom: Double = 4

    private let pink = Color(red: 1, green: 0.31, blue: 0.49)
    private let softPink = Color(red: 1, green: 0.62, blue: 0.73)
    private let confetti = [
        Color(red: 1, green: 0.36, blue: 0.54), Color(red: 1, green: 0.62, blue: 0.73),
        Color(red: 1, green: 0.82, blue: 0.40), Color(red: 0.55, green: 0.77, blue: 1),
        Color(red: 0.72, green: 0.58, blue: 0.96), Color(red: 0.49, green: 0.88, blue: 0.71)
    ]

    var body: some View {
        Canvas { context, size in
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
            case .confetti: drawConfetti(context, size: size, anchor: anchor)
            case .peek: drawPeek(context, size: size, anchor: anchor)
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
            drawHeart(context, x: x, y: y, size: size * back(segment(k, 0, 0.28)),
                      alpha: 1 - segment(k, 0.68, 1), rotation: sin(k * 5 + phase) * 0.18, color: pink)
        }
    }

    private func drawSpray(_ context: GraphicsContext, anchor: CGPoint) {
        for index in 0..<18 {
            let a = unit(index, 1), b = unit(index, 2), c = unit(index, 3)
            let d = unit(index, 4), start = unit(index, 5) * 0.12
            let k = segment(time, start, 1.1 + d * 0.3)
            guard k > 0 else { continue }
            let angle = Double.pi * (0.15 + 0.7 * a)
            let velocity = 38 + b * 52
            let e = easeOut(k)
            drawHeart(context,
                      x: anchor.x + cos(angle) * velocity * e * 1.25,
                      y: anchor.y + 8 + sin(angle) * velocity * e + 34 * k * k,
                      size: (6 + c * 9) * back(segment(k, 0, 0.22)),
                      alpha: 1 - segment(k, 0.6, 1), rotation: (d - 0.5) * 1.4 * k,
                      color: c > 0.6 ? softPink : pink)
        }
    }

    private func drawConfetti(_ context: GraphicsContext, size: CGSize, anchor: CGPoint) {
        for index in 0..<46 {
            let a = unit(index, 10), b = unit(index, 11), c = unit(index, 12)
            let d = unit(index, 13), e = unit(index, 14)
            let k = segment(time, a * 0.45, a * 0.45 + 1.15)
            guard k > 0, k < 1 else { continue }
            let x = anchor.x + (b - 0.5) * min(150, size.width * 0.9) + sin(k * 7 + c * 6) * 7
            let y = barBottom + k * (62 + d * 48)
            var layer = context
            layer.translateBy(x: x, y: y)
            layer.rotate(by: .radians(k * 9 * (e - 0.5) + c * 3))
            layer.scaleBy(x: 1, y: abs(cos(k * 11 + c * 6)) * 0.85 + 0.15)
            layer.opacity = min(segment(k, 0, 0.12), 1 - segment(k, 0.65, 1))
            layer.fill(Path(CGRect(x: -2.5, y: -4, width: 5, height: 8)), with: .color(confetti[index % confetti.count]))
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

        drawEnvelope(context, x: anchor.x, y: y + gone * 14, scale: 0.4 + 0.6 * drop,
                     alpha: alpha, open: open, foldedFront: false)
        if pop <= 0 {
            drawHeart(context, x: anchor.x, y: heartY, size: 26 * rise, color: pink)
        }
        drawEnvelope(context, x: anchor.x, y: y + gone * 14, scale: 0.4 + 0.6 * drop,
                     alpha: alpha, open: open, foldedFront: true)
        if pop > 0, pop < 1 {
            drawHeart(context, x: anchor.x, y: heartY, size: 26 * (1 + pop * 0.55), alpha: 1 - pop, color: pink)
            for index in 0..<8 {
                let angle = Double(index) * .pi / 4 + 0.4
                let distance = 14 + easeOut(pop) * 22
                drawHeart(context, x: anchor.x + cos(angle) * distance, y: heartY + sin(angle) * distance,
                          size: 6 * (1 - pop * 0.5), alpha: 1 - pop, rotation: angle + 1.57,
                          color: index.isMultiple(of: 2) ? confetti[2] : softPink)
            }
        }
    }

    private func drawBeat(_ context: GraphicsContext, anchor: CGPoint) {
        for delay in [0.0, 0.62] {
            let k = segment(time, delay, delay + 0.55)
            guard k > 0, k < 1 else { continue }
            strokeCircle(context, center: anchor, radius: 10 + easeOut(k) * 14,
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
        drawHeart(context, x: x, y: y, size: size * (1 + squash * 0.7),
                  alpha: min(segment(time, 0, 0.1), 1 - segment(time, 1.15, 1.4)),
                  rotation: sin(segment(time, 0.45, 0.9) * 9) * 0.2 * (1 - b), color: pink)
    }

    private func drawRipple(_ context: GraphicsContext, size: CGSize, anchor: CGPoint) {
        var clipped = context
        clipped.clip(to: Path(CGRect(origin: .zero, size: size)))
        for (index, delay) in [0.0, 0.18, 0.36].enumerated() {
            let k = segment(time, delay, delay + 0.9)
            guard k > 0, k < 1 else { continue }
            strokeCircle(clipped, center: anchor, radius: 9 + easeOut(k) * 38,
                         alpha: (1 - k) * (0.85 - Double(index) * 0.2), width: 2.5 - k * 1.5, color: pink)
        }
    }

    private func drawPeek(_ context: GraphicsContext, size: CGSize, anchor: CGPoint) {
        let k = back(segment(time, 0, 0.35)) * (1 - easeInOut(segment(time, 1.2, 1.55)))
        let y = barBottom - 18 + k * 42
        let tilt = sin(segment(time, 0.35, 0.95) * .pi * 2) * 0.25
        var layer = context
        layer.clip(to: Path(CGRect(x: 0, y: barBottom, width: size.width, height: max(0, size.height - barBottom))))
        layer.translateBy(x: anchor.x, y: y)
        layer.rotate(by: .radians(tilt))
        layer.fill(Path(ellipseIn: CGRect(x: -15, y: -15, width: 30, height: 30)), with: .color(Color(red: 1, green: 0.85, blue: 0.89)))
        let emoji = partnerEmoji == "heart" ? "❤️" : partnerEmoji
        layer.draw(Text(emoji).font(.system(size: 20)), at: CGPoint(x: 0, y: 0))
        let heartProgress = segment(time, 0.6, 1.3)
        if heartProgress > 0 {
            drawHeart(context, x: anchor.x + 19 + heartProgress * 8,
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
        let visibleCount = max(2, min(points.count, Int(Double(points.count) * progress)))
        var partial = Path()
        partial.move(to: points[0])
        for point in points.prefix(visibleCount).dropFirst() { partial.addLine(to: point) }
        layer.stroke(partial, with: .color(Color(red: 1, green: 0.23, blue: 0.42)), style: StrokeStyle(lineWidth: 2.4, lineCap: .round, lineJoin: .round))
    }

    private func drawEnvelope(_ context: GraphicsContext, x: Double, y: Double, scale: Double,
                              alpha: Double, open: Double, foldedFront: Bool) {
        var layer = context
        layer.translateBy(x: x, y: y)
        layer.scaleBy(x: scale, y: scale)
        layer.opacity = alpha
        let body = Path(roundedRect: CGRect(x: -17, y: -10, width: 34, height: 23), cornerSize: CGSize(width: 1, height: 1))
        layer.fill(body, with: .color(Color(red: 1, green: 0.965, blue: 0.94)))
        layer.stroke(body, with: .color(Color(red: 0.90, green: 0.54, blue: 0.66)), lineWidth: 1.2)
        if foldedFront {
            var fold = Path()
            fold.move(to: CGPoint(x: -17, y: -10)); fold.addLine(to: CGPoint(x: 0, y: 4))
            fold.addLine(to: CGPoint(x: 17, y: -10)); fold.addLine(to: CGPoint(x: 17, y: 13))
            fold.addLine(to: CGPoint(x: -17, y: 13)); fold.closeSubpath()
            layer.fill(fold, with: .color(Color(red: 1, green: 0.965, blue: 0.94)))
            layer.stroke(fold, with: .color(Color(red: 0.90, green: 0.54, blue: 0.66)), lineWidth: 1.2)
        }
        var flap = Path()
        flap.move(to: CGPoint(x: -17, y: -10))
        flap.addLine(to: CGPoint(x: 0, y: -10 + 14 * (1 - 2 * open)))
        flap.addLine(to: CGPoint(x: 17, y: -10)); flap.closeSubpath()
        layer.fill(flap, with: .color(Color(red: 1, green: 0.91, blue: 0.92)))
        layer.stroke(flap, with: .color(Color(red: 0.90, green: 0.54, blue: 0.66)), lineWidth: 1.2)
        if foldedFront && open <= 0 {
            drawHeart(layer, x: 0, y: 3, size: 9, alpha: alpha, color: pink)
        }
    }

    private func drawHeart(_ context: GraphicsContext, x: Double, y: Double, size: Double,
                           alpha: Double = 1, rotation: Double = 0, color: Color) {
        guard alpha > 0, size > 0 else { return }
        var layer = context
        layer.translateBy(x: x, y: y)
        layer.rotate(by: .radians(rotation))
        layer.scaleBy(x: size / 20, y: size / 20)
        layer.opacity = alpha
        layer.fill(heartPath(), with: .color(color))
        layer.opacity = alpha * 0.55
        layer.fill(Path(ellipseIn: CGRect(x: -6.7, y: -6.4, width: 4.4, height: 2.8)), with: .color(.white))
    }

    private func strokeCircle(_ context: GraphicsContext, center: CGPoint, radius: Double,
                              alpha: Double, width: Double, color: Color) {
        guard alpha > 0, radius > 0 else { return }
        var layer = context
        layer.opacity = alpha
        layer.stroke(Path(ellipseIn: CGRect(x: center.x - radius, y: center.y - radius,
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
            (CGPoint(x: 4, y: -9), CGPoint(x: 1, y: -8), CGPoint(x: 0, y: -6), CGPoint(x: 0, y: -4))
        ]
        var points = [segments[0].0]
        for (start, firstControl, secondControl, end) in segments {
            for step in 1...20 {
                let t = CGFloat(step) / 20
                let one = 1 - t
                points.append(CGPoint(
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
    private func unit(_ index: Int, _ salt: Int) -> Double {
        let value = sin(Double((index + 1) * (salt + 17)) * 12.9898) * 43_758.5453
        return value - floor(value)
    }
}

@MainActor
private final class AnimationPlayback: ObservableObject {
    @Published var style: MessageAnimation = .hearts
    @Published var partnerEmoji = "❤️"
    @Published var startedAt = Date()
    @Published var isPlaying = false
    @Published var barBottom: Double = 26
}

@MainActor
private struct AnimationOverlayView: View {
    @ObservedObject var playback: AnimationPlayback
    @Environment(\.accessibilityReduceMotion) private var reduceMotion

    var body: some View {
        TimelineView(.animation(minimumInterval: 1.0 / 60.0, paused: !playback.isPlaying)) { timeline in
            AnimationArtwork(style: playback.style,
                             time: timeline.date.timeIntervalSince(playback.startedAt),
                             partnerEmoji: playback.partnerEmoji, reduceMotion: reduceMotion, anchorY: AnimationOverlayController.anchorY,
                             barBottom: playback.barBottom)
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
    private weak var pulsingButton: NSStatusBarButton?
    private var playbackIsIncomingMessage = false

    @discardableResult
    func play(_ style: MessageAnimation, partnerEmoji: String?, below statusButton: NSStatusBarButton,
              isIncomingMessage: Bool) -> Bool {
        if playback.isPlaying { finish() }
        let buttonRect = statusButton.convert(statusButton.bounds, to: nil)
        guard let statusWindow = statusButton.window else { return false }
        let screenRect = statusWindow.convertToScreen(buttonRect)
        guard let screen = statusWindow.screen, screen.frame.intersects(screenRect) else { return false }

        let panel = panel ?? makePanel()
        self.panel = panel
        let size = NSSize(width: 320, height: 250)
        // Centre on the avatar, which sits left of the middle when message text is shown.
        let image = (statusButton.cell as? NSButtonCell)?.imageRect(forBounds: statusButton.bounds) ?? statusButton.bounds
        let avatarX = screenRect.minX + image.midX
        playback.barBottom = Self.anchorY + screenRect.height / 2
        panel.setFrame(NSRect(x: avatarX - size.width / 2,
                              y: screenRect.midY + Self.anchorY - size.height,
                              width: size.width, height: size.height), display: false)
        playback.style = style
        playback.partnerEmoji = partnerEmoji ?? "❤️"
        playback.startedAt = Date()
        playback.isPlaying = true
        playbackIsIncomingMessage = isIncomingMessage
        panel.orderFront(nil)
        if style == .beat, !NSWorkspace.shared.accessibilityDisplayShouldReduceMotion { pulse(statusButton) }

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
        let panel = AnimationPanel(contentRect: NSRect(x: 0, y: 0, width: 320, height: 250),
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

    private func pulse(_ button: NSStatusBarButton) {
        button.wantsLayer = true
        guard let layer = button.layer else { return }
        pulsingButton = button
        let animation = CAKeyframeAnimation(keyPath: "transform.scale")
        animation.values = [1, 1.38, 1, 1.26, 1, 1.38, 1]
        animation.keyTimes = [0, 0.12, 0.24, 0.38, 0.50, 0.64, 0.78]
        animation.duration = MessageAnimation.beat.duration
        animation.timingFunction = CAMediaTimingFunction(name: .easeInEaseOut)
        layer.add(animation, forKey: "littleHeartsHeartbeat")
    }

    private func finish() {
        finishWorkItem?.cancel()
        finishWorkItem = nil
        playback.isPlaying = false
        pulsingButton?.layer?.removeAnimation(forKey: "littleHeartsHeartbeat")
        pulsingButton = nil
        panel?.close()
        panel = nil
        playbackIsIncomingMessage = false
        onFinish?()
    }
}
