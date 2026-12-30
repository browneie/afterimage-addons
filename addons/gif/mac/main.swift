import Foundation
import ImageIO
import UniformTypeIdentifiers

/// Reads pictures from Afterimage (BGRA) and writes them as a looping GIF.
func fail(_ message: String) -> Never {
    FileHandle.standardError.write(Data((message + "\n").utf8))
    exit(1)
}
func argument(_ name: String) -> String {
    let all = CommandLine.arguments
    guard let i = all.firstIndex(of: "--" + name), i + 1 < all.count else { fail("--\(name) is missing.") }
    return all[i + 1]
}

guard let width = Int(argument("width")), let height = Int(argument("height")), let count = Int(argument("count")), let fps = Double(argument("fps")), fps > 0,
      let gif = CGImageDestinationCreateWithURL(URL(fileURLWithPath: argument("output")) as CFURL, UTType.gif.identifier as CFString, count, nil) else { fail("Couldn't create the GIF.") }
CGImageDestinationSetProperties(gif, [kCGImagePropertyGIFDictionary: [kCGImagePropertyGIFLoopCount: 0]] as CFDictionary)
let delay = [kCGImagePropertyGIFDictionary: [kCGImagePropertyGIFDelayTime: (100 / fps).rounded() / 100]] as CFDictionary // GIF times are in hundredths of a second
let space = CGColorSpace(name: CGColorSpace.sRGB)!, info = CGBitmapInfo(rawValue: CGImageAlphaInfo.noneSkipFirst.rawValue | CGBitmapInfo.byteOrder32Little.rawValue)
for _ in 0..<count {
    guard let data = try? FileHandle.standardInput.read(upToCount: width * height * 4), data.count == width * height * 4,
          let picture = CGImage(width: width, height: height, bitsPerComponent: 8, bitsPerPixel: 32, bytesPerRow: width * 4, space: space, bitmapInfo: info,
                                provider: CGDataProvider(data: data as CFData)!, decode: nil, shouldInterpolate: false, intent: .defaultIntent) else { fail("The clip ended too soon.") }
    CGImageDestinationAddImage(gif, picture, delay)
}
guard CGImageDestinationFinalize(gif) else { fail("Couldn't write the GIF.") }
