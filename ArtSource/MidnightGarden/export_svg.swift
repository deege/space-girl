import AppKit
import Foundation

let paths = Array(CommandLine.arguments.dropFirst())
guard !paths.isEmpty && paths.count.isMultiple(of: 2) else {
    fatalError("Usage: swift export_svg.swift source.svg output.png [source.svg output.png ...]")
}

for index in stride(from: 0, to: paths.count, by: 2) {
    guard let image = NSImage(contentsOfFile: paths[index]) else {
        fatalError("Could not open \(paths[index])")
    }
    let width = Int(image.size.width)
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
    image.draw(in: NSRect(x: 0, y: 0, width: width, height: height),
        from: .zero, operation: .sourceOver, fraction: 1)
    context.flushGraphics()
    NSGraphicsContext.restoreGraphicsState()

    guard let png = bitmap.representation(using: .png, properties: [:]) else {
        fatalError("Could not encode PNG")
    }
    try png.write(to: URL(fileURLWithPath: paths[index + 1]))
}
