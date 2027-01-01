import Foundation

/// The same three choices as in the settings of the app.
enum Language: String, CaseIterable {
  case albanian, english, englishPrayers

  func name(_ prayer: Prayer) -> String {
    let names = self == .englishPrayers ? ["Fajr", "Dhuhr", "Asr", "Maghrib", "Isha"] : ["Sabahu", "Dreka", "Ikindia", "Akshami", "Jacia"]
    return names[prayer.rawValue]
  }

  func say(_ albanian: String, _ english: String) -> String { self == .albanian ? albanian : english }
}

/// With its minutes compared to the base timetable, as in shared/prayer.ts.
enum City: String, CaseIterable {
  case takvimi, prishtina, ferizaj, gjilani, presheva, podujeva, sharri, vushtrria

  var name: String { rawValue.prefix(1).uppercased() + rawValue.dropFirst() }

  var offset: Int {
    switch self {
    case .takvimi: return 0
    case .presheva: return -2
    case .sharri: return 2
    default: return -1
    }
  }
}

extension Prayer {
  /// The same pictures as in the app.
  var symbol: String {
    switch self {
    case .sabahu: return "sun.horizon.fill"
    case .dreka: return "sun.max.fill"
    case .ikindia: return "sun.min.fill"
    case .akshami: return "sunset.fill"
    case .jacia: return "moon.stars.fill"
    }
  }
}
