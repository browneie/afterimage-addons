import Foundation

/// Reads sound from Afterimage (32-bit floats) and writes it as an MP3 at 192 kbps.
func fail(_ message: String) -> Never {
    FileHandle.standardError.write(Data((message + "\n").utf8))
    exit(1)
}
func argument(_ name: String) -> String {
    let all = CommandLine.arguments
    guard let i = all.firstIndex(of: "--" + name), i + 1 < all.count else { fail("--\(name) is missing.") }
    return all[i + 1]
}

let channels = Int(argument("channels")) ?? 2, output = argument("output")
guard FileManager.default.createFile(atPath: output, contents: nil), let file = FileHandle(forWritingAtPath: output) else { fail("Couldn't write the MP3.") }
let encoder = MP3Encoder(sampleRate: Int(argument("rate")) ?? 48_000, channels: channels, bitrate: 192)
let frame = 4 * channels
var rest = Data()
do {
    while let more = try FileHandle.standardInput.read(upToCount: 1 << 16), !more.isEmpty {
        rest.append(more)
        let frames = rest.count / frame
        let samples = rest.prefix(frames * frame).withUnsafeBytes { raw in (0..<frames * channels).map { raw.loadUnaligned(fromByteOffset: $0 * 4, as: Float.self) } }
        rest = Data(rest.dropFirst(frames * frame))
        try file.write(contentsOf: samples.withUnsafeBufferPointer { encoder.encode($0.baseAddress!, frames: frames) })
    }
    try file.write(contentsOf: encoder.finish())
} catch { fail(error.localizedDescription) }
