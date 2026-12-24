import AppKit
import Foundation

guard CommandLine.arguments.count == 3 else { fatalError("Expected an iconset folder and SVG icon path") }
let folder = URL(fileURLWithPath: CommandLine.arguments[1], isDirectory: true)
let svgURL = URL(fileURLWithPath: CommandLine.arguments[2])
guard let sourceIcon = NSImage(contentsOf: svgURL) else {
    fatalError("Could not load SVG app icon at \(svgURL.path)")
}
try FileManager.default.createDirectory(at: folder, withIntermediateDirectories: true)

func writeIcon(size: Int, name: String) throws {
    let bitmap = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: size, pixelsHigh: size,
                                  bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true,
                                  isPlanar: false, colorSpaceName: .deviceRGB,
                                  bytesPerRow: 0, bitsPerPixel: 0)!
    NSGraphicsContext.saveGraphicsState()
    let context = NSGraphicsContext(bitmapImageRep: bitmap)!
    NSGraphicsContext.current = context
    context.imageInterpolation = .high
    let side = CGFloat(size)

    sourceIcon.draw(in: NSRect(x: 0, y: 0, width: side, height: side),
                    from: .zero, operation: .sourceOver, fraction: 1)

    NSGraphicsContext.restoreGraphicsState()
    guard let png = bitmap.representation(using: .png, properties: [:]) else {
        throw NSError(domain: "LittleHeartsIcon", code: 1)
    }
    try png.write(to: folder.appendingPathComponent(name), options: .atomic)
}

for size in [16, 32, 128, 256, 512] {
    try writeIcon(size: size, name: "icon_\(size)x\(size).png")
    try writeIcon(size: size * 2, name: "icon_\(size)x\(size)@2x.png")
}
