import AppKit
import Foundation

guard CommandLine.arguments.count == 3 else { fatalError("Expected an ICNS output file and iconset folder") }
let output = URL(fileURLWithPath: CommandLine.arguments[1])
let folder = URL(fileURLWithPath: CommandLine.arguments[2], isDirectory: true)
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

    NSColor(srgbRed: 0.98, green: 0.82, blue: 0.87, alpha: 1).setFill()
    NSBezierPath(rect: NSRect(x: 0, y: 0, width: side, height: side)).fill()
    if let symbol = NSImage(systemSymbolName: "heart.fill", accessibilityDescription: "Little Hearts") {
        let config = NSImage.SymbolConfiguration(pointSize: side * 0.65, weight: .regular)
            .applying(NSImage.SymbolConfiguration(paletteColors: [.systemPink]))
        symbol.withSymbolConfiguration(config)?.draw(in: NSRect(x: side * 0.17, y: side * 0.17,
                                                                  width: side * 0.66, height: side * 0.66))
    }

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

func appendBigEndian(_ value: UInt32, to data: inout Data) {
    var value = value.bigEndian
    withUnsafeBytes(of: &value) { data.append(contentsOf: $0) }
}

let representations: [(String, String)] = [
    ("icp4", "icon_16x16.png"),
    ("icp5", "icon_16x16@2x.png"),
    ("icp6", "icon_32x32@2x.png"),
    ("ic07", "icon_128x128.png"),
    ("ic08", "icon_128x128@2x.png"),
    ("ic09", "icon_256x256@2x.png"),
    ("ic10", "icon_512x512@2x.png")
]
var payload = Data()
for (type, filename) in representations {
    let image = try Data(contentsOf: folder.appendingPathComponent(filename))
    payload.append(Data(type.utf8))
    appendBigEndian(UInt32(image.count + 8), to: &payload)
    payload.append(image)
}
var icon = Data("icns".utf8)
appendBigEndian(UInt32(payload.count + 8), to: &icon)
icon.append(payload)
try icon.write(to: output, options: .atomic)
