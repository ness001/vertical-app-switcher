import Foundation
import zlib

// Validate ZIP metadata before invoking the system extractor. This contract deliberately
// excludes links, resource forks, encryption, ZIP64, and arbitrary bundle payloads.
enum UpdateArchive {
    static let maximumDownload = 128 * 1024 * 1024
    static let maximumExpanded = 256 * 1024 * 1024
    static let appName = "Vertical App Switcher.app"
    static let files: Set<String> = ["Contents/Info.plist", "Contents/MacOS/VerticalAppSwitcher",
        "Contents/Resources/LICENSE", "Contents/Resources/NOTICE", "Contents/_CodeSignature/CodeResources"]
    // Older releases shipped no locale files. Only these exact new paths are optional.
    private static let localeFiles: Set<String> = [
        "Contents/Resources/en.lproj/Localizable.strings",
        "Contents/Resources/zh-Hans.lproj/Localizable.strings"]
    static let directories: Set<String> = ["", "Contents/", "Contents/MacOS/", "Contents/Resources/", "Contents/_CodeSignature/",
        "Contents/Resources/en.lproj/", "Contents/Resources/zh-Hans.lproj/"]

    static func validate(_ data: Data) throws {
        func fail() -> UpdateError { .invalid("The update ZIP has an unsupported or unsafe layout.") }
        func number(_ offset: Int, _ count: Int) throws -> UInt64 {
            guard offset >= 0, count <= data.count, offset <= data.count - count else { throw fail() }
            return (0..<count).reduce(0) { $0 | UInt64(data[offset + $1]) << ($1 * 8) }
        }
        guard data.count >= 22, data.count <= maximumDownload else { throw fail() }
        // Release ZIPs have no archive comment; rejecting it makes the end record unambiguous.
        let end = data.count - 22
        guard try number(end, 4) == 0x06054b50,
              try number(end + 4, 2) == 0, try number(end + 6, 2) == 0,
              try number(end + 8, 2) == number(end + 10, 2),
              try number(end + 20, 2) == 0 else { throw fail() }
        let count = Int(try number(end + 10, 2))
        let centralSize = Int(try number(end + 12, 4))
        let centralStart = Int(try number(end + 16, 4))
        guard (1...32).contains(count), centralStart + centralSize == end else { throw fail() }
        var cursor = centralStart
        var total = 0
        var seen = Set<String>()
        var regions: [Range<Int>] = []
        for _ in 0..<count {
            guard try number(cursor, 4) == 0x02014b50 else { throw fail() }
            let flags = try number(cursor + 8, 2)
            let method = try number(cursor + 10, 2)
            let compressed = Int(try number(cursor + 20, 4))
            let expanded = Int(try number(cursor + 24, 4))
            let nameLength = Int(try number(cursor + 28, 2))
            let extraLength = Int(try number(cursor + 30, 2))
            let commentLength = Int(try number(cursor + 32, 2))
            let attributes = try number(cursor + 38, 4)
            let local = Int(try number(cursor + 42, 4))
            let next = cursor + 46 + nameLength + extraLength + commentLength
            guard flags & ~UInt64(0x080e) == 0, [UInt64(0), 8].contains(method),
                  extraLength == 0, commentLength == 0, try number(cursor + 34, 2) == 0,
                  next <= end, nameLength > 0 else { throw fail() }
            let nameData = data.subdata(in: (cursor + 46)..<(cursor + 46 + nameLength))
            guard nameData.allSatisfy({ $0 >= 32 && $0 < 127 }), let name = String(data: nameData, encoding: .utf8),
                  name.hasPrefix(appName + "/"), seen.insert(name).inserted else { throw fail() }
            let relative = String(name.dropFirst(appName.count + 1))
            let directory = name.hasSuffix("/")
            guard directory ? directories.contains(relative) : (files.contains(relative) || localeFiles.contains(relative)) else { throw fail() }
            let kind = (attributes >> 16) & 0xf000
            guard kind == 0 || kind == (directory ? 0x4000 : 0x8000),
                  !directory || (expanded == 0 && compressed == 0) else { throw fail() }
            total += expanded
            guard total <= maximumExpanded,
                  try number(local, 4) == 0x04034b50,
                  try number(local + 6, 2) == flags, try number(local + 8, 2) == method,
                  try number(local + 26, 2) == UInt64(nameLength), try number(local + 28, 2) == 0 else { throw fail() }
            let payload = local + 30 + nameLength
            guard payload <= centralStart, compressed <= centralStart - payload,
                  data.subdata(in: (local + 30)..<payload) == nameData else { throw fail() }
            if flags & 8 == 0 {
                guard try number(local + 14, 4) == number(cursor + 16, 4),
                      try number(local + 18, 4) == UInt64(compressed),
                      try number(local + 22, 4) == UInt64(expanded) else { throw fail() }
            }
            try verifyPayload(data, offset: payload, compressed: compressed, expanded: expanded,
                              checksum: UInt32(try number(cursor + 16, 4)), method: method)
            regions.append(local..<(payload + compressed))
            cursor = next
        }
        guard cursor == end, files.subtracting(["Contents/_CodeSignature/CodeResources"]).allSatisfy({ seen.contains(appName + "/" + $0) }) else { throw fail() }
        let sorted = regions.sorted { $0.lowerBound < $1.lowerBound }
        guard sorted.first?.lowerBound == 0 else { throw fail() }
        for index in 1..<sorted.count where sorted[index].lowerBound < sorted[index - 1].upperBound { throw fail() }
    }

    private static func verifyPayload(_ data: Data, offset: Int, compressed: Int, expanded: Int,
                                      checksum: UInt32, method: UInt64) throws {
        let invalid = UpdateError.invalid("The ZIP payload exceeds its declared size or fails its CRC check.")
        try data.withUnsafeBytes { (bytes: UnsafeRawBufferPointer) in
            let source = bytes.baseAddress!.advanced(by: offset).assumingMemoryBound(to: Bytef.self)
            if method == 0 {
                guard compressed == expanded, UInt32(crc32(0, source, uInt(compressed))) == checksum else { throw invalid }
                return
            }
            var stream = z_stream()
            guard inflateInit2_(&stream, -MAX_WBITS, ZLIB_VERSION, Int32(MemoryLayout<z_stream>.size)) == Z_OK else { throw invalid }
            defer { inflateEnd(&stream) }
            stream.next_in = UnsafeMutablePointer(mutating: source)
            stream.avail_in = uInt(compressed)
            var buffer = [UInt8](repeating: 0, count: 65536)
            var crc: uLong = 0
            var result: Int32 = Z_OK
            repeat {
                result = buffer.withUnsafeMutableBufferPointer { output in
                    stream.next_out = output.baseAddress
                    stream.avail_out = uInt(output.count)
                    let result = inflate(&stream, Z_NO_FLUSH)
                    let produced = output.count - Int(stream.avail_out)
                    crc = crc32(crc, output.baseAddress, uInt(produced))
                    return result
                }
                guard stream.total_out <= expanded, result == Z_OK || result == Z_STREAM_END else { throw invalid }
            } while result != Z_STREAM_END
            guard stream.total_out == expanded, stream.total_in == compressed, UInt32(crc) == checksum else { throw invalid }
        }
    }
}
