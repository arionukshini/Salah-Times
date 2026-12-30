import ExpoModulesCore

struct Track: Record {
  @Field var id = ""
  @Field var url = ""
  @Field var title = ""
  @Field var artist = ""
  @Field var album = ""
  @Field var cover = ""
  @Field var seconds = 0.0
}

struct PlayerOptions: Record {
  @Field var rate = 1.0
  @Field var repeatOne = false
  /// When to stop, in milliseconds since 1970. Zero is never.
  @Field var sleepAt = 0.0
  @Field var sleepAtEnd = false
}

struct WantedFile: Record {
  @Field var hash = ""
  @Field var url = ""
  @Field var bytes = 0
}

struct WantedCover: Record {
  @Field var name = ""
  @Field var url = ""
}

public class RecitationsModule: Module {
  private let player = Player()
  private let network = Connection()

  public func definition() -> ModuleDefinition {
    Name("Recitations")

    Events("onState", "onMoved", "onEnded", "onButton", "onSlept", "onNetwork", "onProgress", "onSaved", "onLost")

    Constant("folder") {
      Folder.root.absoluteString
    }

    OnCreate {
      let send: (String, [String: Any]) -> Void = { [weak self] name, body in
        self?.sendEvent(name, body)
      }
      Downloads.shared.send = send
      DispatchQueue.main.async {
        self.player.send = send
        self.network.changed = { [weak self] online in
          send("onNetwork", ["online": online])
          if online {
            self?.player.networkCame()
          }
        }
        self.network.start()
      }
    }

    OnStartObserving("onNetwork") {
      DispatchQueue.main.async {
        self.network.tell()
      }
    }

    OnDestroy {
      let player = self.player
      DispatchQueue.main.async {
        player.stop()
      }
    }

    // MARK: Listening

    AsyncFunction("load") { (track: Track, position: Double, play: Bool) in
      self.player.load(track, at: position, play: play)
    }.runOnQueue(.main)

    AsyncFunction("setNext") { (track: Track?) in
      self.player.setNext(track)
    }.runOnQueue(.main)

    AsyncFunction("describe") { (track: Track) in
      self.player.describe(track)
    }.runOnQueue(.main)

    AsyncFunction("setOptions") { (options: PlayerOptions) in
      self.player.setOptions(options)
    }.runOnQueue(.main)

    AsyncFunction("play") {
      self.player.play()
    }.runOnQueue(.main)

    AsyncFunction("pause") {
      self.player.pause()
    }.runOnQueue(.main)

    AsyncFunction("seek") { (seconds: Double) in
      self.player.seek(to: seconds)
    }.runOnQueue(.main)

    AsyncFunction("stop") {
      self.player.stop()
    }.runOnQueue(.main)

    // MARK: Files

    Function("saved") { () -> [String: Any] in
      ["audio": Folder.sizes(), "covers": Folder.names(in: Folder.covers)]
    }

    AsyncFunction("download") { (files: [WantedFile]) in
      Downloads.shared.add(files)
    }

    AsyncFunction("cancel") { (hashes: [String]) in
      Downloads.shared.cancel(hashes)
    }

    AsyncFunction("remove") { (hashes: [String]) in
      for hash in hashes {
        try? FileManager.default.removeItem(at: Folder.audioFile(hash))
      }
    }

    AsyncFunction("keepCovers") { (covers: [WantedCover]) async -> [String] in
      await Folder.keep(covers)
    }

    /// Removes what is not in the list any more.
    AsyncFunction("clean") { (hashes: [String], covers: [String]) in
      Folder.clean(Folder.audio, keeping: Set(hashes.map { "\($0).mp3" }))
      Folder.clean(Folder.covers, keeping: Set(covers))
    }
  }
}
