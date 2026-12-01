import AppKit
import Foundation

var paths = Array(CommandLine.arguments.dropFirst())
let panorama = paths.first == "--panorama"
if panorama { paths.removeFirst() }
guard !paths.isEmpty && paths.count.isMultiple(of: 2) else {
    fatalError("Usage: swift export_svg.swift [--panorama] source.svg output.png [source.svg output.png ...]")
}

/// Draws a horizontal slice of an SVG master at native scale.
func export(_ image: NSImage, left: Int, width: Int, to path: String) throws {
    let height = Int(image.size.height)
    guard let bitmap = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: width,
        pixelsHigh: height, bitsPerSample: 8, samplesPerPixel: 4, hasAlpha: true,
        isPlanar: false, colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0),
        let context = NSGraphicsContext(bitmapImageRep: bitmap) else {
        fatalError("Could not create a transparent bitmap")
    }

    NSGraphicsContext.saveGraphicsState()
    NSGraphicsContext.current = context
    context.imageInterpolation = .high
    NSColor.clear.setFill()
    NSRect(x: 0, y: 0, width: width, height: height).fill()
    image.draw(in: NSRect(x: -Double(left), y: 0, width: image.size.width, height: image.size.height),
        from: .zero, operation: .sourceOver, fraction: 1)
    context.flushGraphics()
    NSGraphicsContext.restoreGraphicsState()

    guard let png = bitmap.representation(using: .png, properties: [:]) else {
        fatalError("Could not encode PNG")
    }
    try png.write(to: URL(fileURLWithPath: path))
}

for index in stride(from: 0, to: paths.count, by: 2) {
    guard let image = NSImage(contentsOfFile: paths[index]) else {
        fatalError("Could not open \(paths[index])")
    }
    let width = Int(image.size.width)
    let destination = paths[index + 1]
    if panorama {
        let panelWidth = 640
        guard width > 0, width.isMultiple(of: panelWidth), image.size.height == 540 else {
            fatalError("Panoramas must be 540 px tall and a multiple of 640 px wide.")
        }
        let prefix = (destination as NSString).deletingPathExtension
        for panel in 0..<(width / panelWidth) {
            let path = prefix + String(format: "-%02d.png", panel + 1)
            try export(image, left: panel * panelWidth, width: panelWidth, to: path)
        }
    } else {
        try export(image, left: 0, width: width, to: destination)
    }
}
