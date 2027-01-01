import SwiftUI
import WidgetKit

extension Color {
  init(_ hex: UInt32) {
    self.init(red: Double(hex >> 16 & 0xFF) / 255, green: Double(hex >> 8 & 0xFF) / 255, blue: Double(hex & 0xFF) / 255)
  }

  static let accent = Color(0x0F87F1)
  static let soft = Color.white.opacity(0.72)
}

/// The color of the sky, always dark enough for white words.
struct SkyView: View {
  let sky: Sky

  var body: some View {
    ZStack {
      LinearGradient(colors: colors, startPoint: .top, endPoint: .bottom)
      RadialGradient(colors: [light.opacity(0.55), light.opacity(0)], center: center, startRadius: 0, endRadius: 190)
    }
  }

  private var colors: [Color] {
    switch sky {
    case .night: return [Color(0x0A1A33), Color(0x030A12)]
    case .dawn: return [Color(0x16264F), Color(0x54375F)]
    case .day: return [Color(0x0E5FB3), Color(0x0A2C55)]
    case .dusk: return [Color(0x1B2150), Color(0x5B2F45)]
    }
  }

  private var light: Color {
    switch sky {
    case .night: return Color(0x2C5C9E)
    case .dawn: return Color(0xF2A35E)
    case .day: return Color(0x68BCFF)
    case .dusk: return Color(0xF0784A)
    }
  }

  private var center: UnitPoint {
    switch sky {
    case .night, .day: return .topTrailing
    case .dawn: return .bottomLeading
    case .dusk: return .bottomTrailing
    }
  }
}

/// Counts down by itself, without a new picture from the widget.
struct Countdown: View {
  let now: Now

  var body: some View {
    Text(timerInterval: now.date...now.next.at, countsDown: true)
      .monospacedDigit()
      .lineLimit(1)
      .minimumScaleFactor(0.6)
  }
}

/// How much of the time between two prayers has passed. It moves by itself too.
struct Way: View {
  let now: Now

  var body: some View {
    ProgressView(timerInterval: now.since...now.next.at, countsDown: false) {
      EmptyView()
    } currentValueLabel: {
      EmptyView()
    }
  }
}

// On the home screen

struct SmallView: View {
  let now: Now
  let city: City
  let language: Language

  var body: some View {
    VStack(alignment: .leading, spacing: 0) {
      HStack(spacing: 6) {
        Image(systemName: now.next.prayer.symbol)
          .font(.system(size: 17, weight: .semibold))
        Spacer(minLength: 0)
        if city != .takvimi {
          Text(city.name).font(.system(size: 11, weight: .medium)).foregroundStyle(Color.soft).lineLimit(1)
        }
      }
      Spacer(minLength: 4)
      Text(language.name(now.next.prayer)).font(.system(size: 21, weight: .bold)).lineLimit(1)
      Text(Takvimi.clock(now.next.at)).font(.system(size: 15, weight: .medium)).monospacedDigit().foregroundStyle(Color.soft)
      Spacer(minLength: 4)
      Countdown(now: now).font(.system(size: 27, weight: .semibold, design: .rounded)).widgetAccentable()
      Way(now: now).tint(.white).padding(.top, 5)
    }
    .foregroundStyle(.white)
  }
}

struct MediumView: View {
  let now: Now
  let city: City
  let language: Language

  var body: some View {
    VStack(spacing: 0) {
      HStack(alignment: .center) {
        VStack(alignment: .leading, spacing: 1) {
          Text(city == .takvimi ? language.say("Më pas", "Up next") : "\(language.say("Më pas", "Up next")), \(city.name)")
            .font(.system(size: 12, weight: .medium)).foregroundStyle(Color.soft)
          Text("\(language.name(now.next.prayer)) \(Takvimi.clock(now.next.at))").font(.system(size: 20, weight: .bold)).monospacedDigit()
        }
        .lineLimit(1)
        Spacer(minLength: 8)
        Countdown(now: now)
          .font(.system(size: 27, weight: .semibold, design: .rounded))
          .multilineTextAlignment(.trailing)
          .frame(maxWidth: 130, alignment: .trailing)
          .widgetAccentable()
      }
      Spacer(minLength: 8)
      HStack(spacing: 5) {
        ForEach(now.today.prayers, id: \.self) { time in column(time) }
      }
    }
    .foregroundStyle(.white)
  }

  private func column(_ time: PrayerTime) -> some View {
    let isNow = time.prayer == now.current
    return VStack(spacing: 4) {
      Image(systemName: time.prayer.symbol).font(.system(size: 14, weight: .medium)).frame(height: 18)
      Text(language.name(time.prayer)).font(.system(size: 11, weight: .medium)).minimumScaleFactor(0.75)
      Text(Takvimi.clock(time.at)).font(.system(size: 14, weight: .bold)).monospacedDigit().minimumScaleFactor(0.75)
    }
    .lineLimit(1)
    .padding(.vertical, 8)
    .padding(.horizontal, 2)
    .frame(maxWidth: .infinity)
    .background(isNow ? Color.accent : Color.white.opacity(0.1), in: RoundedRectangle(cornerRadius: 13, style: .continuous))
    // What is over today steps back a little.
    .opacity(isNow || time.at > now.date ? 1 : 0.6)
  }
}

// On the lock screen, where iOS chooses the colors

struct CircleView: View {
  let now: Now
  let language: Language

  var body: some View {
    ZStack {
      AccessoryWidgetBackground()
      Gauge(value: now.share) {
        EmptyView()
      } currentValueLabel: {
        VStack(spacing: 0) {
          Image(systemName: now.next.prayer.symbol).font(.system(size: 12, weight: .semibold))
          Text(Takvimi.clock(now.next.at)).font(.system(size: 13, weight: .bold)).monospacedDigit()
        }
      }
      .gaugeStyle(.accessoryCircularCapacity)
      .widgetAccentable()
    }
    .accessibilityElement()
    .accessibilityLabel("\(language.name(now.next.prayer)) \(Takvimi.clock(now.next.at))")
  }
}

struct RectangleView: View {
  let now: Now
  let language: Language

  var body: some View {
    VStack(alignment: .leading, spacing: 1) {
      HStack(spacing: 5) {
        Image(systemName: now.next.prayer.symbol)
        Text("\(language.name(now.next.prayer)) \(Takvimi.clock(now.next.at))").monospacedDigit()
      }
      .font(.system(size: 15, weight: .semibold))
      .widgetAccentable()
      Countdown(now: now).font(.system(size: 22, weight: .bold, design: .rounded))
      Way(now: now)
    }
    .lineLimit(1)
    .frame(maxWidth: .infinity, alignment: .leading)
  }
}

struct LineView: View {
  let now: Now
  let language: Language

  var body: some View {
    Label("\(language.name(now.next.prayer)) \(Takvimi.clock(now.next.at))", systemImage: now.next.prayer.symbol)
  }
}
