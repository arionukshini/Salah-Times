import Foundation

enum Prayer: Int, CaseIterable {
  case sabahu, dreka, ikindia, akshami, jacia
}

struct PrayerTime: Hashable {
  let prayer: Prayer
  let at: Date
}

struct PrayerDay {
  let prayers: [PrayerTime]
  let sunrise: Date

  func at(_ prayer: Prayer) -> Date { prayers[prayer.rawValue].at }
}

/// The prayer times for Kosovo, worked out in the same way as in shared/prayer.ts.
/// They are in the widget itself, so it needs neither the app nor the internet.
enum Takvimi {
  static let calendar = calendar(in: TimeZone(identifier: "Europe/Belgrade")!) // the clock in Kosovo
  private static let utc = calendar(in: TimeZone(identifier: "UTC")!)

  private static let table: [String: [Double]] = {
    guard
      let file = Bundle.main.url(forResource: "prayer-times", withExtension: "json"),
      let data = try? Data(contentsOf: file),
      let table = try? JSONDecoder().decode([String: [Double]].self, from: data)
    else { fatalError("The prayer times are missing") } // an empty widget is better than a wrong time
    return table
  }()

  /// - Parameter offset: minutes of the city compared to the base timetable
  static func day(_ moment: Date, shift: Int = 0, offset: Int) -> PrayerDay {
    let today = calendar.dateComponents([.year, .month, .day], from: moment)
    let start = utc.date(byAdding: .day, value: shift, to: utc.date(from: today)!)!
    let date = utc.dateComponents([.month, .day], from: start)
    let row = table[String(format: "%02d-%02d", date.month!, date.day!)]!
    // The table holds winter time (UTC+1), so one hour earlier is UTC.
    let times = row.map { start.addingTimeInterval(($0 - 60 + Double(offset)) * 60) }
    // First comes imsaku, and sabahu is 20 minutes after it. The second one is the sunrise.
    let prayers = [times[0].addingTimeInterval(20 * 60)] + times[2...]
    return PrayerDay(prayers: zip(Prayer.allCases, prayers).map(PrayerTime.init), sunrise: times[1])
  }

  static func clock(_ moment: Date) -> String {
    let time = calendar.dateComponents([.hour, .minute], from: moment)
    return String(format: "%02d:%02d", time.hour!, time.minute!)
  }

  private static func calendar(in zone: TimeZone) -> Calendar {
    var calendar = Calendar(identifier: .gregorian)
    calendar.timeZone = zone
    return calendar
  }
}

/// How high the sun stands. It gives the widgets their color.
enum Sky {
  case night, dawn, day, dusk
}

/// Everything that a widget shows at one moment.
struct Now {
  let date: Date
  /// None from sunrise to dreka, when it is not the time of any prayer.
  let current: Prayer?
  let next: PrayerTime
  /// When the last prayer time began, to see how much of the way to the next one is done.
  let since: Date
  let today: PrayerDay
  let sky: Sky

  init(_ date: Date, offset: Int) {
    let days = [-1, 0, 1].map { Takvimi.day(date, shift: $0, offset: offset) }
    let all = days.flatMap(\.prayers)
    let index = all.firstIndex { $0.at > date }!
    let last = all[index - 1]
    let today = days[1]
    self.date = date
    self.today = today
    next = all[index]
    since = last.at
    current = last.prayer == .sabahu && date >= today.sunrise ? nil : last.prayer
    sky =
      date < today.at(.sabahu) || date >= today.at(.jacia) ? .night
      : date < today.sunrise ? .dawn
      : date < today.at(.akshami) ? .day : .dusk
  }

  /// How much of the way from the last prayer time to the next one is done.
  var share: Double { date.timeIntervalSince(since) / next.at.timeIntervalSince(since) }

  /// The moments at which something changes, for a little more than a day. In between the clock counts by itself,
  /// and only the ring on the lock screen needs a step now and then.
  static func changes(from date: Date, offset: Int) -> [Date] {
    let steps = (1...96).map { date.addingTimeInterval(Double($0) * 15 * 60) }
    let coming = (0..<3).flatMap { shift -> [Date] in
      let day = Takvimi.day(date, shift: shift, offset: offset)
      let midnight = Takvimi.calendar.date(byAdding: .day, value: shift + 1, to: Takvimi.calendar.startOfDay(for: date))!
      return day.prayers.map(\.at) + [day.sunrise, midnight]
    }
    return [date] + Set(coming.filter { $0 > date && $0 <= steps[95] } + steps).sorted()
  }
}
