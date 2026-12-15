import CryptoKit
import ExpoModulesCore
import os

/// Saves recitations on the phone. iOS does the work, so it goes on with the phone locked or the app
/// closed, waits while there is no internet, and continues a file where it was cut.
final class Downloads: NSObject, URLSessionDownloadDelegate {
  static let shared = Downloads()
  static let identifier = "com.arionukshini.SalahTimes.recitations"

  private static let tries = 5 // in a row, without anything new

  var send: ((String, [String: Any]) -> Void)?

  private let log = Logger(subsystem: "com.arionukshini.SalahTimes", category: "downloads")
  private let queue = OperationQueue()
  private var finished: (() -> Void)?

  // Only used on the queue.
  private var stopped: Set<Int> = []
  private var failures: [String: Int] = [:]
  private var told: [String: Date] = [:]

  private lazy var session: URLSession = {
    let options = URLSessionConfiguration.background(withIdentifier: Self.identifier)
    options.httpMaximumConnectionsPerHost = 3
    options.isDiscretionary = false
    options.sessionSendsLaunchEvents = true
    options.urlCache = nil
    return URLSession(configuration: options, delegate: self, delegateQueue: queue)
  }()

  private override init() {
    super.init()
    queue.maxConcurrentOperationCount = 1
  }

  /// iOS opened the app because all downloads are done. It wants to know when they are in their place.
  func wake(_ done: @escaping () -> Void) {
    finished = done
    _ = session
  }

  func add(_ files: [WantedFile]) {
    session.getAllTasks { [self] tasks in
      let running = Set(tasks.filter { $0.state == .running }.compactMap { File($0)?.hash })
      for file in files where !running.contains(file.hash) {
        guard let url = URL(string: file.url) else { continue }
        failures[file.hash] = nil
        start(session.downloadTask(with: url), File(hash: file.hash, bytes: file.bytes))
      }
    }
  }

  func cancel(_ hashes: [String]) {
    let unwanted = Set(hashes)
    session.getAllTasks { [self] tasks in
      for task in tasks {
        guard let file = File(task), unwanted.contains(file.hash) else { continue }
        stopped.insert(task.taskIdentifier)
        task.cancel()
      }
    }
  }

  // MARK: What iOS tells

  func urlSession(
    _ session: URLSession, downloadTask task: URLSessionDownloadTask,
    didWriteData new: Int64, totalBytesWritten done: Int64, totalBytesExpectedToWrite: Int64
  ) {
    guard let file = File(task), !stopped.contains(task.taskIdentifier) else { return }
    failures[file.hash] = nil
    let now = Date()
    if let last = told[file.hash], now.timeIntervalSince(last) < 0.25 { return }
    told[file.hash] = now
    send?("onProgress", ["hash": file.hash, "bytes": Int(done)])
  }

  func urlSession(_ session: URLSession, downloadTask task: URLSessionDownloadTask, didFinishDownloadingTo place: URL) {
    guard let file = File(task), !stopped.contains(task.taskIdentifier) else { return }
    let status = (task.response as? HTTPURLResponse)?.statusCode ?? 0
    if status == 429 || status >= 500 {
      again(task, file, with: nil, later: true)
      return
    }
    guard (200..<300).contains(status), Folder.size(of: place) == file.bytes, Self.hash(of: place) == file.hash else {
      log.error("\(file.hash, privacy: .public) is not what the list says, status \(status)")
      // Once more from the start, in case it was only put together wrong.
      if (200..<300).contains(status), failures[file.hash] == nil {
        again(task, file, with: nil, later: false)
      } else {
        lose(file, because: "changed")
      }
      return
    }
    do {
      let saved = Folder.audioFile(file.hash)
      try? FileManager.default.removeItem(at: saved)
      try FileManager.default.moveItem(at: place, to: saved)
      // It has to open while the phone is locked.
      try FileManager.default.setAttributes([.protectionKey: FileProtectionType.completeUntilFirstUserAuthentication], ofItemAtPath: saved.path)
      failures[file.hash] = nil
      told[file.hash] = nil
      log.info("\(file.hash, privacy: .public) saved")
      send?("onSaved", ["hash": file.hash])
    } catch {
      log.error("\(file.hash, privacy: .public) could not be moved: \(error.localizedDescription, privacy: .public)")
      lose(file, because: "space")
    }
  }

  func urlSession(_ session: URLSession, task: URLSessionTask, didCompleteWithError error: Error?) {
    guard let error = error as NSError?, let file = File(task) else { return }
    if stopped.remove(task.taskIdentifier) != nil { return }
    log.error("\(file.hash, privacy: .public) was cut: \(error.domain, privacy: .public) \(error.code)")
    // From "cannot create the file" to "cannot move the file".
    let isDisk = error.domain == NSURLErrorDomain && (NSURLErrorCannotMoveFile...NSURLErrorCannotCreateFile).contains(error.code)
    if isDisk || (error.domain == NSPOSIXErrorDomain && error.code == Int(ENOSPC)) {
      lose(file, because: "space")
    } else {
      again(task, file, with: error.userInfo[NSURLSessionDownloadTaskResumeData] as? Data, later: false)
    }
  }

  func urlSessionDidFinishEvents(forBackgroundURLSession session: URLSession) {
    DispatchQueue.main.async {
      self.finished?()
      self.finished = nil
    }
  }

  // MARK: Going on

  private func start(_ task: URLSessionDownloadTask, _ file: File) {
    task.taskDescription = file.text
    task.countOfBytesClientExpectsToReceive = Int64(file.bytes)
    task.resume()
  }

  /// Continues with what is there already, when iOS kept it.
  private func again(_ task: URLSessionTask, _ file: File, with part: Data?, later: Bool) {
    let failed = (failures[file.hash] ?? 0) + 1
    failures[file.hash] = failed
    guard failed <= Self.tries, let url = task.originalRequest?.url else {
      lose(file, because: "network")
      return
    }
    session.getAllTasks { [self] tasks in
      // The same file may have been asked for again in the meantime.
      for other in tasks where other.state == .running && File(other)?.hash == file.hash {
        if part == nil { return }
        stopped.insert(other.taskIdentifier)
        other.cancel()
      }
      let next = part.map { session.downloadTask(withResumeData: $0) } ?? session.downloadTask(with: url)
      if later || failed > 2 {
        next.earliestBeginDate = Date(timeIntervalSinceNow: Double(failed) * 5)
      }
      start(next, file)
    }
  }

  private func lose(_ file: File, because reason: String) {
    failures[file.hash] = nil
    told[file.hash] = nil
    send?("onLost", ["hash": file.hash, "reason": reason])
  }

  private static func hash(of url: URL) -> String? {
    guard let file = try? FileHandle(forReadingFrom: url) else { return nil }
    defer { try? file.close() }
    var sum = SHA256()
    while true {
      let more = autoreleasepool { () -> Bool in
        guard let part = try? file.read(upToCount: 1 << 20), !part.isEmpty else { return false }
        sum.update(data: part)
        return true
      }
      if !more { break }
    }
    return sum.finalize().prefix(8).map { String(format: "%02x", $0) }.joined()
  }

  /// What is remembered with each download, also after the app was closed.
  private struct File {
    let hash: String
    let bytes: Int

    var text: String { "\(hash) \(bytes)" }

    init(hash: String, bytes: Int) {
      self.hash = hash
      self.bytes = bytes
    }

    init?(_ task: URLSessionTask) {
      let parts = (task.taskDescription ?? "").split(separator: " ")
      guard parts.count == 2, let bytes = Int(parts[1]) else { return nil }
      self.init(hash: String(parts[0]), bytes: bytes)
    }
  }
}

public class DownloadsSubscriber: ExpoAppDelegateSubscriber {
  public func application(
    _ application: UIApplication, handleEventsForBackgroundURLSession identifier: String,
    completionHandler: @escaping () -> Void
  ) {
    if identifier == Downloads.identifier {
      Downloads.shared.wake(completionHandler)
    } else {
      completionHandler()
    }
  }
}
