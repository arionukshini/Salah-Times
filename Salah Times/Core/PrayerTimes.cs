using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace SalahTimes.Core
{
    public enum PrayerId { Sabahu, Dreka, Ikindia, Akshami, Jacia }

    public enum ExtraId { Lindja, Duha, Treta, Mesnata, Nata }

    public sealed class City
    {
        public City(string name, int offset)
        {
            Name = name;
            Offset = offset;
        }

        public string Name { get; }

        /// <summary>Minutes compared to the base Takvimi timetable (Takvimi 2026, page 6).</summary>
        public int Offset { get; }

        public string OffsetText => (Offset > 0 ? "+" : Offset < 0 ? "−" : "") + Math.Abs(Offset) + " min";

        public override string ToString() => Name;
    }

    public sealed class Prayer
    {
        public PrayerId Id;
        public DateTime At;

        public string Name => PrayerTimes.NameOf(Id);
    }

    public sealed class Extra
    {
        public ExtraId Id;
        public string Name;
        public string Note;
        public DateTime From;
        public DateTime? To;

        public string Clock => To == null
            ? PrayerTimes.Clock(From)
            : PrayerTimes.Clock(From) + " – " + PrayerTimes.Clock(To.Value);
    }

    /// <summary>
    /// Prayer times for Kosovo, the same rules as shared/prayer.ts. Every DateTime here is
    /// UTC; <see cref="Local"/> turns one into the clock in Kosovo.
    /// </summary>
    public static class PrayerTimes
    {
        public static readonly City[] Cities =
        {
            new City("Default", 0),
            new City("Prishtina", -1),
            new City("Ferizaj", -1),
            new City("Gjilani", -1),
            new City("Presheva", -2),
            new City("Podujeva", -1),
            new City("Sharri", 2),
            new City("Vushtrria", -1)
        };

        // Albanian and English, each followed by its form in "koha e sabahut".
        private static readonly string[][] Names =
        {
            new[] { "Sabahu", "sabahut", "Fajr", "Fajrit" },
            new[] { "Dreka", "drekës", "Dhuhr", "Dhuhrit" },
            new[] { "Ikindia", "ikindisë", "Asr", "Asrit" },
            new[] { "Akshami", "akshamit", "Maghrib", "Maghribit" },
            new[] { "Jacia", "jacisë", "Isha", "Ishasë" }
        };

        private static readonly string[] Weekdays = { "E diel", "E hënë", "E martë", "E mërkurë", "E enjte", "E premte", "E shtunë" };

        private static readonly string[] Months =
        {
            "janar", "shkurt", "mars", "prill", "maj", "qershor",
            "korrik", "gusht", "shtator", "tetor", "nëntor", "dhjetor"
        };

        // Month and day -> imsaku, sunrise, dreka, ikindia, akshami, jacia in minutes, winter time.
        private static readonly Dictionary<string, int[]> Table =
            Json.Embedded<Dictionary<string, int[]>>("prayer-times.json");

        public static string NameOf(PrayerId id) => Names[(int)id][Texts.Current.EnglishPrayers ? 2 : 0];

        /// <summary>The name inside an Albanian sentence: "sabahut", as in "koha e sabahut".</summary>
        public static string Of(PrayerId id) => Names[(int)id][Texts.Current.EnglishPrayers ? 3 : 1];

        public static City FindCity(string name) => Cities.FirstOrDefault(city => city.Name == name) ?? Cities[0];

        /// <summary>The clock in Kosovo: one hour after UTC, or two in summer.</summary>
        public static DateTime Local(DateTime utc)
        {
            DateTime start = LastSunday(utc.Year, 3).AddHours(1);
            DateTime end = LastSunday(utc.Year, 10).AddHours(1);
            return utc.AddHours(utc >= start && utc < end ? 2 : 1);
        }

        public static string Clock(DateTime utc) => Local(utc).ToString("HH':'mm");

        /// <summary>"11:34, Ferizaj". Default is the plain timetable, so there is no city to name.</summary>
        public static string ClockIn(DateTime utc, City city) => city == Cities[0] ? Clock(utc) : $"{Clock(utc)}, {city}";

        public static Prayer[] For(DateTime now, City city, int shift = 0)
        {
            DateTime[] day = ReadDay(now, city, shift);
            return new[]
            {
                new Prayer { Id = PrayerId.Sabahu, At = day[0] },
                new Prayer { Id = PrayerId.Dreka, At = day[2] },
                new Prayer { Id = PrayerId.Ikindia, At = day[3] },
                new Prayer { Id = PrayerId.Akshami, At = day[4] },
                new Prayer { Id = PrayerId.Jacia, At = day[5] }
            };
        }

        public static Extra[] ExtrasFor(DateTime now, City city)
        {
            DateTime[] day = ReadDay(now, city, 0);
            DateTime sunrise = day[1], dreka = day[2];
            (DateTime akshami, DateTime sabahu) = NightFor(now, city);
            TimeSpan night = sabahu - akshami;
            string fajr = NameOf(PrayerId.Sabahu);
            return new[]
            {
                new Extra { Id = ExtraId.Lindja, Name = Name("Lindja e diellit", "Sunrise"), Note = Texts.Say($"Mbaron koha e {Of(PrayerId.Sabahu)}", $"The time of {fajr} ends"), From = sunrise },
                new Extra { Id = ExtraId.Duha, Name = "Duha", Note = Texts.Say($"15 min pas lindjes, deri 10 min para {Of(PrayerId.Dreka)}", $"15 min after sunrise, until 10 min before {NameOf(PrayerId.Dreka)}"), From = sunrise.AddMinutes(15), To = dreka.AddMinutes(-10) },
                new Extra { Id = ExtraId.Treta, Name = Name("1/3 e natës", "1/3 of the night"), Note = Texts.Say("Mbaron e treta e parë e natës", "The first third of the night ends"), From = akshami + Part(night, 1, 3) },
                new Extra { Id = ExtraId.Mesnata, Name = Name("Mesi i natës", "Middle of the night"), Note = Texts.Say($"Gjysma mes {Of(PrayerId.Akshami)} dhe {Of(PrayerId.Sabahu)}", $"Halfway between {NameOf(PrayerId.Akshami)} and {fajr}"), From = akshami + Part(night, 1, 2) },
                new Extra { Id = ExtraId.Nata, Name = Name("Namazi i natës", "Night prayer"), Note = Texts.Say("Fillon e treta e fundit e natës", "The last third of the night begins"), From = akshami + Part(night, 2, 3) }
            };
        }

        private static string Name(string albanian, string english) => Texts.Current.EnglishPrayers ? english : albanian;

        /// <summary>Akshami to sabahu: the night we are in, also after midnight, or else the coming one.</summary>
        public static (DateTime Akshami, DateTime Sabahu) NightFor(DateTime now, City city)
        {
            int evening = now < ReadDay(now, city, 0)[0] ? -1 : 0;
            return (ReadDay(now, city, evening)[4], ReadDay(now, city, evening + 1)[0]);
        }

        /// <summary>The prayer whose time it is now, or null from sunrise to dreka.</summary>
        public static Prayer Current(DateTime now, City city)
        {
            Prayer last = For(now, city, -1).Concat(For(now, city)).Last(prayer => prayer.At <= now);
            return last.Id == PrayerId.Sabahu && now >= ReadDay(now, city, 0)[1] ? null : last;
        }

        public static Prayer Next(DateTime now, City city) =>
            For(now, city).Concat(For(now, city, 1)).First(prayer => prayer.At > now);

        public static string DateLabel(DateTime now)
        {
            DateTime date = Local(now);
            return Texts.Say(
                $"{Weekdays[(int)date.DayOfWeek]}, {date.Day} {Months[date.Month - 1]} {date.Year}",
                date.ToString("dddd, d MMMM yyyy", CultureInfo.InvariantCulture));
        }

        /// <summary>Sabahu, sunrise, dreka, ikindia, akshami and jacia of one day in Kosovo.</summary>
        private static DateTime[] ReadDay(DateTime now, City city, int shift)
        {
            DateTime date = Local(now).Date.AddDays(shift);
            int[] row = Table[date.ToString("MM'-'dd")];
            // The table holds winter time (UTC+1), so one hour earlier is UTC.
            DateTime[] day = row.Select(minutes => date.AddMinutes(minutes - 60 + city.Offset)).ToArray();
            day[0] = day[0].AddMinutes(20); // Sabahu is 20 minutes after imsaku.
            return day;
        }

        private static TimeSpan Part(TimeSpan whole, int parts, int of) => TimeSpan.FromTicks(whole.Ticks * parts / of);

        private static DateTime LastSunday(int year, int month)
        {
            DateTime last = new DateTime(year, month, DateTime.DaysInMonth(year, month), 0, 0, 0, DateTimeKind.Utc);
            return last.AddDays(-(int)last.DayOfWeek);
        }
    }
}
