import AVFoundation
import Combine
import MediaPlayer
import os
import UIKit

/// Plays one recitation and already knows the next one, so it goes on with the phone locked.
/// The lock screen, the control center and the buttons of headphones work too.
/// Everything here runs on the main thread.
final class Player {
  private static let tries = 3 // in a row, before it says that there is no internet
  private static let longWait = 15 // seconds in which nothing comes
  private static let giveUp: TimeInterval = 180 // it should not start again at night

  var send: ((String, [String: Any]) -> Void)?

  private let log = Logger(subsystem: "com.arionukshini.SalahTimes", category: "player")
  private let sessionQueue = DispatchQueue(label: "com.arionukshini.SalahTimes.sound")

  private var player = AVQueuePlayer()
  private var options = PlayerOptions()
  private var track: Track?
  private var item: AVPlayerItem?
  private var next: (track: Track, item: AVPlayerItem)?

  private var wanted = false // playing, or about to
  private var failed = false
  private var broken = false // it has to be opened again
  private var interrupted = false // by a call or another app
  private var target: Double? // on the way to this place
  private var heard = 0.0

  private var timer: Timer?
  private var tried = 0
  private var silent = 0 // seconds
  private var steady = 0 // seconds
  private var still = 0 // seconds
  private var loaded = 0.0
  private var failedAt = Date()

  private var ofPlayer: Set<AnyCancellable> = []
  private var ofItem: Set<AnyCancellable> = []
  private var ofPhone: [NSObjectProtocol] = []
  private var buttons: [(MPRemoteCommand, Any)] = []
  private var artwork: (address: String, picture: MPMediaItemArtwork)?
  private var rest = UIBackgroundTaskIdentifier.invalid

  // MARK: What the app asks for

  func load(_ track: Track, at place: Double, play: Bool) {
    connect()
    self.track = track
    tried = 0
    failed = false
    interrupted = false
    wanted = play
    next = nil
    open(at: place)
    showCover()
  }

  func setNext(_ track: Track?) {
    if let old = next {
      if let track, old.track.id == track.id && old.track.url == track.url {
        next = (track, old.item) // maybe in another language
        return
      }
      player.remove(old.item)
      next = nil
    }
    guard let track, item != nil, let new = makeItem(track) else { return }
    next = (track, new)
    player.insert(new, after: nil)
  }

  /// The names are in another language now.
  func describe(_ track: Track) {
    guard track.id == self.track?.id else { return }
    self.track = track
    showInfo()
  }

  func setOptions(_ options: PlayerOptions) {
    self.options = options
    player.defaultRate = Float(options.rate)
    if player.rate > 0 { player.rate = Float(options.rate) }
    showInfo()
    tell()
  }

  func play() {
    guard track != nil else { return }
    interrupted = false
    wanted = true
    if options.sleepAt > 0, options.sleepAt <= now { options.sleepAt = 0 }
    if failed || item == nil {
      tried = 0
      open(at: place)
      return
    }
    start()
    tell()
  }

  func pause() {
    interrupted = false
    stopPlaying()
  }

  func seek(to seconds: Double) {
    guard track != nil else { return }
    let place = max(0, min(seconds, length - 0.5))
    heard = place
    target = place
    if item?.status == .readyToPlay { goToTarget() }
    tell()
  }

  func stop() {
    wanted = false
    interrupted = false
    track = nil
    next = nil
    close()
    timer?.invalidate()
    timer = nil
    for (command, handler) in buttons { command.removeTarget(handler) }
    buttons = []
    MPNowPlayingInfoCenter.default().nowPlayingInfo = nil
    endRest()
    sessionQueue.async {
      try? AVAudioSession.sharedInstance().setActive(false, options: .notifyOthersOnDeactivation)
    }
  }

  func networkCame() {
    if wanted && (failed || broken) { open(at: place) }
  }

  // MARK: Playing

  private var now: Double { Date().timeIntervalSince1970 * 1000 }

  private var isMoving: Bool { wanted && target == nil && player.timeControlStatus == .playing }

  private var place: Double {
    if let target { return target }
    guard let item, item.status == .readyToPlay, !broken else { return heard }
    let seconds = item.currentTime().seconds
    return seconds.isFinite ? seconds : heard
  }

  /// In seconds. A single verse does not say how long it is before it is loaded.
  private var length: Double {
    guard let track, track.seconds <= 0 else { return track?.seconds ?? 0 }
    let seconds = item?.duration.seconds ?? 0
    return seconds.isFinite ? seconds : 0
  }

  private func makeItem(_ track: Track) -> AVPlayerItem? {
    guard let url = URL(string: track.url) else { return nil }
    let item = AVPlayerItem(url: url)
    // Far ahead, so that a tunnel or an elevator is not heard.
    if !url.isFileURL { item.preferredForwardBufferDuration = 600 }
    return item
  }

  private func open(at place: Double) {
    guard let track, let item = makeItem(track) else { return }
    log.info("open \(track.id, privacy: .public) at \(place) try \(self.tried)")
    close()
    heard = place
    target = place > 0 ? place : nil
    use(item)
    player.insert(item, after: nil)
    if let next, let again = makeItem(next.track) {
      self.next = (next.track, again)
      player.insert(again, after: nil)
    }
    if wanted { start() }
    showInfo()
    tell()
  }

  private func close() {
    ofItem = []
    item = nil
    broken = false
    failed = false
    target = nil
    silent = 0
    steady = 0
    still = 0
    loaded = 0
    player.pause()
    player.removeAllItems()
  }

  private func use(_ item: AVPlayerItem) {
    self.item = item
    ofItem = []
    item.publisher(for: \.status).receive(on: DispatchQueue.main).sink { [weak self, weak item] status in
      guard let self, let item, item === self.item else { return }
      if status == .readyToPlay {
        self.goToTarget()
      } else if status == .failed {
        self.log.error("failed: \(String(describing: item.error), privacy: .public)")
        self.broken = true
        self.tell()
      }
    }.store(in: &ofItem)

    let center = NotificationCenter.default
    center.publisher(for: .AVPlayerItemDidPlayToEndTime, object: item).receive(on: DispatchQueue.main).sink { [weak self] _ in
      self?.ended()
    }.store(in: &ofItem)
    center.publisher(for: .AVPlayerItemFailedToPlayToEndTime, object: item).receive(on: DispatchQueue.main).sink { [weak self] _ in
      self?.log.error("did not play to the end")
      self?.broken = true
      self?.tell()
    }.store(in: &ofItem)
  }

  private func goToTarget() {
    guard let item, let target else { return }
    item.seek(to: CMTime(seconds: target, preferredTimescale: 600), toleranceBefore: .zero, toleranceAfter: .zero) { [weak self, weak item] _ in
      DispatchQueue.main.async {
        guard let self, item === self.item, self.target == target else { return }
        self.target = nil
        if self.wanted { self.start() }
        self.showInfo()
        self.tell()
      }
    }
  }

  private func start() {
    if timer == nil {
      let timer = Timer(timeInterval: 1, repeats: true) { [weak self] _ in self?.tick() }
      RunLoop.main.add(timer, forMode: .common)
      self.timer = timer
    }
    sessionQueue.async { [log] in
      do {
        try AVAudioSession.sharedInstance().setActive(true)
      } catch {
        log.error("session: \(error.localizedDescription, privacy: .public)")
      }
    }
    // Before the first place is reached, the beginning would be heard.
    if target == nil || item?.status == .readyToPlay { player.play() }
  }

  private func stopPlaying() {
    heard = place
    wanted = false
    player.pause()
    timer?.invalidate()
    timer = nil
    endRest()
    showInfo()
    tell()
  }

  private func ended() {
    log.info("ended \(self.track?.id ?? "", privacy: .public)")
    if options.sleepAtEnd {
      sleep()
      seek(to: 0)
    } else if options.repeatOne {
      seek(to: 0) // and it starts from there
    } else if let next {
      self.next = nil
      track = next.track
      heard = 0
      target = nil
      tried = 0
      silent = 0
      steady = 0
      loaded = 0
      use(next.item)
      if player.currentItem !== next.item { player.advanceToNextItem() }
      start()
      showInfo()
      showCover()
      send?("onMoved", ["id": next.track.id])
      tell()
    } else {
      stopPlaying()
      seek(to: 0)
      if let track { send?("onEnded", ["id": track.id]) }
    }
  }

  private func sleep() {
    options.sleepAt = 0
    options.sleepAtEnd = false
    stopPlaying()
    send?("onSlept", [:])
  }

  /// Once a second while it should play.
  private func tick() {
    guard wanted, let item else { return }
    if options.sleepAt > 0, options.sleepAt <= now {
      sleep()
      return
    }
    if failed {
      silent += 1
      if Date().timeIntervalSince(failedAt) > Self.giveUp {
        wanted = false
        timer?.invalidate()
        timer = nil
        endRest()
      } else if silent % 10 == 0 {
        open(at: heard)
      }
    } else if broken || player.currentItem !== item {
      again()
    } else if isMoving {
      heard = place
      silent = 0
      still = 0
      steady += 1
      if steady > 5 { tried = 0 }
      endRest()
    } else if player.timeControlStatus == .paused && target == nil {
      // Nobody here stopped it, so it was iOS.
      still += 1
      if still > 2 { stopPlaying() }
      return
    } else {
      steady = 0
      takeRest()
      let more = item.loadedTimeRanges.reduce(0.0) { $0 + $1.timeRangeValue.duration.seconds }
      silent = more > loaded ? 0 : silent + 1
      loaded = more
      if silent >= Self.longWait { again() }
    }
    tell()
  }

  /// The connection was lost: opens it once more at the same place.
  private func again() {
    tried += 1
    if tried <= Self.tries {
      open(at: place)
      return
    }
    log.error("no internet")
    let place = self.place
    if tried == Self.tries + 1 { failedAt = Date() }
    close()
    heard = place
    item = track.flatMap(makeItem)
    failed = true
    showInfo()
  }

  private func tell() {
    guard let track else { return }
    send?("onState", [
      "id": track.id,
      "playing": wanted && !failed,
      "loading": wanted && !failed && !isMoving,
      "failed": failed,
      "position": place,
      "rate": isMoving ? Double(player.rate) : 0.0
    ])
  }

  // MARK: With the phone locked

  /// iOS stops an app that is silent. This gives it some time until the sound is there.
  private func takeRest() {
    guard rest == .invalid else { return }
    rest = UIApplication.shared.beginBackgroundTask(withName: "sound") { [weak self] in self?.endRest() }
  }

  private func endRest() {
    guard rest != .invalid else { return }
    UIApplication.shared.endBackgroundTask(rest)
    rest = .invalid
  }

  private func connect() {
    if ofPlayer.isEmpty { follow() }
    guard buttons.isEmpty else { return }
    let center = MPRemoteCommandCenter.shared()
    add(center.playCommand) { $0.play() }
    add(center.pauseCommand) { $0.pause() }
    add(center.togglePlayPauseCommand) { $0.wanted ? $0.pause() : $0.play() }
    add(center.nextTrackCommand) { $0.send?("onButton", ["name": "next"]) }
    add(center.previousTrackCommand) { $0.send?("onButton", ["name": "previous"]) }
    let handler = center.changePlaybackPositionCommand.addTarget { [weak self] event in
      guard let self, let event = event as? MPChangePlaybackPositionCommandEvent else { return .commandFailed }
      self.seek(to: event.positionTime)
      return .success
    }
    buttons.append((center.changePlaybackPositionCommand, handler))

    guard ofPhone.isEmpty else { return }
    let session = AVAudioSession.sharedInstance()
    // Heard with the silent switch on too. It waits when the navigation speaks, instead of getting quieter.
    try? session.setCategory(.playback, mode: .spokenAudio)
    on(AVAudioSession.interruptionNotification, of: session) { player, info in player.interruption(info) }
    on(AVAudioSession.routeChangeNotification, of: session) { player, info in
      // The headphones are out, so the whole room would hear it.
      let reason = info[AVAudioSessionRouteChangeReasonKey] as? UInt
      if reason == AVAudioSession.RouteChangeReason.oldDeviceUnavailable.rawValue, player.wanted { player.pause() }
    }
    on(AVAudioSession.mediaServicesWereResetNotification, of: session) { player, _ in
      guard player.track != nil else { return }
      let place = player.heard
      player.player = AVQueuePlayer()
      player.follow()
      try? AVAudioSession.sharedInstance().setCategory(.playback, mode: .spokenAudio)
      player.setOptions(player.options)
      player.open(at: place)
    }
  }

  private func follow() {
    ofPlayer = []
    player.actionAtItemEnd = .pause
    player.allowsExternalPlayback = false
    player.publisher(for: \.timeControlStatus).receive(on: DispatchQueue.main).sink { [weak self] _ in
      guard let self, self.item != nil else { return }
      self.showInfo()
      self.tell()
    }.store(in: &ofPlayer)
  }

  private func add(_ command: MPRemoteCommand, _ action: @escaping (Player) -> Void) {
    command.isEnabled = true
    buttons.append((command, command.addTarget { [weak self] _ in
      guard let self, self.track != nil else { return .noSuchContent }
      action(self)
      return .success
    }))
  }

  private func on(_ name: Notification.Name, of object: Any, _ action: @escaping (Player, [AnyHashable: Any]) -> Void) {
    ofPhone.append(NotificationCenter.default.addObserver(forName: name, object: object, queue: .main) { [weak self] note in
      if let self { action(self, note.userInfo ?? [:]) }
    })
  }

  private func interruption(_ info: [AnyHashable: Any]) {
    let type = info[AVAudioSessionInterruptionTypeKey] as? UInt
    if type == AVAudioSession.InterruptionType.began.rawValue {
      guard wanted else { return }
      stopPlaying()
      interrupted = true
    } else if interrupted {
      interrupted = false
      let options = AVAudioSession.InterruptionOptions(rawValue: info[AVAudioSessionInterruptionOptionKey] as? UInt ?? 0)
      if options.contains(.shouldResume) { play() }
    }
  }

  private func showInfo() {
    guard let track else { return }
    var info: [String: Any] = [
      MPMediaItemPropertyTitle: track.title,
      MPMediaItemPropertyArtist: track.artist,
      MPMediaItemPropertyAlbumTitle: track.album,
      MPMediaItemPropertyPlaybackDuration: length,
      MPNowPlayingInfoPropertyElapsedPlaybackTime: place,
      MPNowPlayingInfoPropertyPlaybackRate: isMoving ? Double(player.rate) : 0.0,
      MPNowPlayingInfoPropertyDefaultPlaybackRate: options.rate,
      MPNowPlayingInfoPropertyMediaType: MPNowPlayingInfoMediaType.audio.rawValue
    ]
    if let artwork, artwork.address == track.cover { info[MPMediaItemPropertyArtwork] = artwork.picture }
    MPNowPlayingInfoCenter.default().nowPlayingInfo = info
  }

  private func showCover() {
    guard let address = track?.cover, artwork?.address != address, let url = URL(string: address) else { return }
    URLSession.shared.dataTask(with: url) { [weak self] data, _, _ in
      guard let data, let picture = UIImage(data: data) else { return }
      let artwork = MPMediaItemArtwork(boundsSize: picture.size) { _ in picture }
      DispatchQueue.main.async {
        guard let self, self.track?.cover == address else { return }
        self.artwork = (address, artwork)
        self.showInfo()
      }
    }.resume()
  }
}
