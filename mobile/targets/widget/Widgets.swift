import AppIntents
import SwiftUI
import WidgetKit

struct Entry: TimelineEntry {
  let now: Now
  var city = City.takvimi
  var language = Language.albanian

  var date: Date { now.date }

  static func all(from date: Date, city: City, language: Language) -> [Entry] {
    Now.changes(from: date, offset: city.offset).map { Entry(now: Now($0, offset: city.offset), city: city, language: language) }
  }
}

// The choices in "Edit Widget". Nothing has to come from the app, so the widgets also work with a free Apple ID.

@available(iOS 17, *)
enum CityChoice: String, AppEnum {
  case takvimi, prishtina, ferizaj, gjilani, presheva, podujeva, sharri, vushtrria

  static let typeDisplayRepresentation: TypeDisplayRepresentation = "Qyteti / City"
  static let caseDisplayRepresentations: [CityChoice: DisplayRepresentation] = [
    .takvimi: "Takvimi", .prishtina: "Prishtina", .ferizaj: "Ferizaj", .gjilani: "Gjilani",
    .presheva: "Presheva", .podujeva: "Podujeva", .sharri: "Sharri", .vushtrria: "Vushtrria"
  ]
}

@available(iOS 17, *)
enum LanguageChoice: String, AppEnum {
  case albanian, english, englishPrayers

  static let typeDisplayRepresentation: TypeDisplayRepresentation = "Gjuha / Language"
  static let caseDisplayRepresentations: [LanguageChoice: DisplayRepresentation] = [
    .albanian: "Shqip", .english: "English", .englishPrayers: "English (Fajr, Dhuhr, Asr)"
  ]
}

@available(iOS 17, *)
struct Choices: WidgetConfigurationIntent {
  static let title: LocalizedStringResource = "Salah Times"

  @Parameter(title: "Qyteti / City", default: .takvimi)
  var city: CityChoice

  @Parameter(title: "Gjuha / Language", default: .albanian)
  var language: LanguageChoice
}

@available(iOS 17, *)
struct ChosenTimes: AppIntentTimelineProvider {
  func placeholder(in context: Context) -> Entry { Entry(now: Now(.now, offset: 0)) }

  func snapshot(for choices: Choices, in context: Context) async -> Entry { entries(choices)[0] }

  func timeline(for choices: Choices, in context: Context) async -> Timeline<Entry> { Timeline(entries: entries(choices), policy: .atEnd) }

  private func entries(_ choices: Choices) -> [Entry] {
    Entry.all(from: .now, city: City(rawValue: choices.city.rawValue) ?? .takvimi, language: Language(rawValue: choices.language.rawValue) ?? .albanian)
  }
}

/// Before iOS 17 there is nothing to choose.
struct PlainTimes: TimelineProvider {
  func placeholder(in context: Context) -> Entry { Entry(now: Now(.now, offset: 0)) }

  func getSnapshot(in context: Context, completion: @escaping (Entry) -> Void) { completion(placeholder(in: context)) }

  func getTimeline(in context: Context, completion: @escaping (Timeline<Entry>) -> Void) {
    completion(Timeline(entries: Entry.all(from: .now, city: .takvimi, language: .albanian), policy: .atEnd))
  }
}

struct EntryView: View {
  @Environment(\.widgetFamily) private var family
  let entry: Entry

  var body: some View {
    switch family {
    case .accessoryCircular: CircleView(now: entry.now, language: entry.language).onSky(nil)
    case .accessoryRectangular: RectangleView(now: entry.now, language: entry.language).onSky(nil)
    case .accessoryInline: LineView(now: entry.now, language: entry.language).onSky(nil)
    case .systemMedium: MediumView(now: entry.now, city: entry.city, language: entry.language).onSky(entry.now.sky)
    default: SmallView(now: entry.now, city: entry.city, language: entry.language).onSky(entry.now.sky)
    }
  }
}

private extension View {
  /// From iOS 17 on the background is given apart, so that iOS can leave it out.
  @ViewBuilder func onSky(_ sky: Sky?) -> some View {
    if #available(iOS 17, *) {
      containerBackground(for: .widget) { if let sky { SkyView(sky: sky) } }
    } else if let sky {
      padding().frame(maxWidth: .infinity, maxHeight: .infinity).background(SkyView(sky: sky))
    } else {
      self
    }
  }
}

private let families: [WidgetFamily] = [.systemSmall, .systemMedium, .accessoryCircular, .accessoryRectangular, .accessoryInline]
private let title = "Kohët e namazit"
private let about = "Namazi i radhës dhe sa kohë ka deri tek ai."

@available(iOS 17, *)
struct ChosenWidget: Widget {
  var body: some WidgetConfiguration {
    AppIntentConfiguration(kind: "times", intent: Choices.self, provider: ChosenTimes()) { EntryView(entry: $0) }
      .configurationDisplayName(title)
      .description(about)
      .supportedFamilies(families)
  }
}

struct PlainWidget: Widget {
  var body: some WidgetConfiguration {
    StaticConfiguration(kind: "times", provider: PlainTimes()) { EntryView(entry: $0) }
      .configurationDisplayName(title)
      .description(about)
      .supportedFamilies(families)
  }
}

@available(iOS 17, *)
struct ChosenBundle: WidgetBundle {
  var body: some Widget { ChosenWidget() }
}

struct PlainBundle: WidgetBundle {
  var body: some Widget { PlainWidget() }
}

@main
enum Main {
  static func main() {
    if #available(iOS 17, *) {
      ChosenBundle.main()
    } else {
      PlainBundle.main()
    }
  }
}
