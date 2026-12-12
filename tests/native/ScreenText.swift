import Foundation
import ImageIO
import Vision

// Match the rendered Unity screen outside the device. The selected iPhone Pro has a 3x display.
let args = CommandLine.arguments
guard args.count == 3, let source = CGImageSourceCreateWithURL(URL(fileURLWithPath: args[1]) as CFURL, nil),
      let image = CGImageSourceCreateImageAtIndex(source, 0, nil) else { exit(2) }
let options: [CFString: Any] = [kCGImageSourceCreateThumbnailFromImageAlways: true, kCGImageSourceThumbnailMaxPixelSize: 1748]
let sample = CGImageSourceCreateThumbnailAtIndex(source, 0, options as CFDictionary) ?? image
let terms = args[2].lowercased().components(separatedBy: "|")
let directions: [CGImagePropertyOrientation] = image.width > image.height ? [.up, .down] : [.left, .right]
for direction in directions {
    let request = VNRecognizeTextRequest()
    request.recognitionLevel = .accurate
    request.usesLanguageCorrection = false
    try VNImageRequestHandler(cgImage: sample, orientation: direction).perform([request])
    for observation in request.results ?? [] {
        guard let text = observation.topCandidates(1).first?.string.lowercased(),
              terms.contains(where: { text.contains($0) }) else { continue }
        let box = observation.boundingBox
        // IDB sends HID touches in the raw framebuffer's coordinate space.
        let horizontal = box.midX, vertical = 1 - box.midY
        let raw: CGPoint
        switch direction {
        case .left: raw = CGPoint(x: 1 - vertical, y: horizontal)
        case .right: raw = CGPoint(x: vertical, y: 1 - horizontal)
        case .down: raw = CGPoint(x: 1 - horizontal, y: 1 - vertical)
        default: raw = CGPoint(x: horizontal, y: vertical)
        }
        let x = raw.x * CGFloat(image.width) / 3
        let y = raw.y * CGFloat(image.height) / 3
        print("\(Int(x.rounded())) \(Int(y.rounded()))")
        exit(0)
    }
}
exit(1)
