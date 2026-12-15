import Foundation

/// Where the sound and the covers are kept. iOS never empties it, and it is not part of the iCloud backup.
enum Folder {
  static let root: URL = {
    var folder = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask)[0]
      .appendingPathComponent("Recitations", isDirectory: true)
    for name in ["audio", "covers"] {
      try? FileManager.default.createDirectory(at: folder.appendingPathComponent(name), withIntermediateDirectories: true)
    }
    var values = URLResourceValues()
    values.isExcludedFromBackup = true
    try? folder.setResourceValues(values)
    return folder
  }()

  static let audio = root.appendingPathComponent("audio", isDirectory: true)
  static let covers = root.appendingPathComponent("covers", isDirectory: true)

  static func audioFile(_ hash: String) -> URL {
    audio.appendingPathComponent("\(hash).mp3")
  }

  static func names(in folder: URL) -> [String] {
    (try? FileManager.default.contentsOfDirectory(atPath: folder.path)) ?? []
  }

  static func size(of file: URL) -> Int {
    (try? file.resourceValues(forKeys: [.fileSizeKey]).fileSize) ?? 0
  }

  /// The downloaded recitations and how large each file is.
  static func sizes() -> [String: Int] {
    var sizes: [String: Int] = [:]
    for name in names(in: audio) where name.hasSuffix(".mp3") {
      sizes[String(name.dropLast(4))] = size(of: audio.appendingPathComponent(name))
    }
    return sizes
  }

  static func clean(_ folder: URL, keeping wanted: Set<String>) {
    for name in names(in: folder) where !wanted.contains(name) {
      try? FileManager.default.removeItem(at: folder.appendingPathComponent(name))
    }
  }

  /// Gets the covers that are missing, and answers with all that are there.
  static func keep(_ wanted: [WantedCover]) async -> [String] {
    let there = Set(names(in: covers))
    await withTaskGroup(of: Void.self) { group in
      for cover in wanted where !there.contains(cover.name) {
        guard let url = URL(string: cover.url) else { continue }
        let file = covers.appendingPathComponent(cover.name)
        group.addTask {
          guard let (data, answer) = try? await URLSession.shared.data(from: url),
            (answer as? HTTPURLResponse)?.statusCode == 200 else { return }
          try? data.write(to: file, options: .atomic)
        }
      }
    }
    return names(in: covers)
  }
}
