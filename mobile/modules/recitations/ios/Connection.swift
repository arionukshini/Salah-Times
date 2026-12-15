import Foundation
import Network

/// Tells when the internet comes and goes.
final class Connection {
  var changed: ((Bool) -> Void)?

  private let monitor = NWPathMonitor()
  private var online: Bool?

  func start() {
    monitor.pathUpdateHandler = { [weak self] path in
      guard let self else { return }
      let now = path.status == .satisfied
      guard now != self.online else { return }
      self.online = now
      self.changed?(now)
    }
    monitor.start(queue: .main)
  }

  /// Says once more how it is, for who starts to listen later.
  func tell() {
    if let online { changed?(online) }
  }

  deinit {
    monitor.cancel()
  }
}
