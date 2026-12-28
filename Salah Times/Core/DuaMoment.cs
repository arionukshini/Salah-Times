using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace SalahTimes.Core
{
    /// <summary>What decides the time of a moment.</summary>
    internal enum DuaTime { Clock, Prayer, EveryPrayer }

    /// <summary>One dua in the daily rundown, and how many times a day it is said there.</summary>
    [DataContract]
    internal sealed class DuaEntry
    {
        public const int MostTimes = 10;

        [DataMember(Name = "id")] private string id;
        [DataMember(Name = "times")] private int times;

        public DuaEntry(Dua dua, int times = 1)
        {
            id = dua.Id;
            Times = times;
        }

        public Dua Dua => Duas.Find(id);
        public int Times { get => Math.Max(1, Math.Min(MostTimes, times)); set => times = value; }
    }

    /// <summary>A part of the day with its duas, like "Before sleep".</summary>
    [DataContract]
    internal sealed class DuaMoment
    {
        public const int DayMinutes = 24 * 60;
        private const int FarthestFromPrayer = 180;

        [DataMember(Name = "id")] public string Id { get; private set; }
        [DataMember(Name = "name")] private string ownName; // only when the user gave it one
        [DataMember(Name = "time")] public DuaTime Time;
        [DataMember(Name = "prayer")] public PrayerId Prayer;
        [DataMember(Name = "minutes")] private int minutes;
        [DataMember(Name = "remind")] public bool Remind; // a notification when it comes
        [DataMember(Name = "duas")] public List<DuaEntry> Entries { get; private set; }

        public DuaMoment(string id, DuaTime time, int minutes, PrayerId prayer = PrayerId.Sabahu)
        {
            Id = id;
            Time = time;
            Prayer = prayer;
            Entries = new List<DuaEntry>();
            this.minutes = minutes;
        }

        /// <summary>The clock as minutes since midnight, or the minutes after the prayer. Before it they are negative.</summary>
        public int Minutes
        {
            get => Time == DuaTime.Clock
                ? (minutes % DayMinutes + DayMinutes) % DayMinutes
                : Math.Max(-FarthestFromPrayer, Math.Min(FarthestFromPrayer, minutes));
            set => minutes = value;
        }

        public string Name
        {
            get => ownName ?? DefaultName;
            set => ownName = string.IsNullOrWhiteSpace(value) || value.Trim() == DefaultName ? null : value.Trim();
        }

        /// <summary>How many times a day something new in it is said.</summary>
        public int UsualTimes => Time == DuaTime.EveryPrayer ? 5 : 1;

        public string Icon
        {
            get
            {
                switch (Id)
                {
                    case "waking": return "IconSunrise";
                    case "fajr": return "IconHaze";
                    case "leaving": return "IconDoor";
                    case "prayer": return "IconMosque";
                    case "dhikr": return "IconDhikr";
                    case "salawat": return "IconSparkles";
                    case "home": return "IconHome";
                    case "evening": return "IconSunset";
                    case "sleep": return "IconBed";
                    default: return "IconClock";
                }
            }
        }

        private string DefaultName
        {
            get
            {
                switch (Id)
                {
                    case "waking": return Texts.Say("Kur zgjohesh", "Waking up");
                    case "fajr": return PrayerTimes.NameOf(PrayerId.Sabahu);
                    case "leaving": return Texts.Say("Kur del nga shtëpia", "Leaving the house");
                    case "prayer": return Texts.Say("Pas namazit", "After the prayer");
                    case "dhikr": return Texts.Say("Dhikër", "Dhikr");
                    case "salawat": return Texts.Say("Salavate", "Salawat");
                    case "home": return Texts.Say("Kur kthehesh në shtëpi", "Coming home");
                    case "evening": return Texts.Say("Mbrëmja", "Evening");
                    case "sleep": return Texts.Say("Para gjumit", "Before sleep");
                    default: return Texts.Say("Moment i ri", "New moment");
                }
            }
        }

        /// <summary>"30 min before Fajr", or nothing when it has a clock time of its own.</summary>
        public string Relation
        {
            get
            {
                if (Time == DuaTime.Clock) return "";
                bool every = Time == DuaTime.EveryPrayer;
                string albanian = every ? "çdo namazi" : PrayerTimes.Of(Prayer);
                string english = every ? "every prayer" : PrayerTimes.NameOf(Prayer);
                int distance = Math.Abs(Minutes);
                if (Minutes == 0) return every ? Texts.Say("Me çdo namaz", "With every prayer") : Texts.Say($"Kur hyn koha e {albanian}", $"When {english} begins");
                return Minutes < 0
                    ? Texts.Say($"{distance} min para {albanian}", $"{distance} min before {english}")
                    : Texts.Say($"{distance} min pas {albanian}", $"{distance} min after {english}");
            }
        }

        /// <summary>False when the file held something this version cannot use.</summary>
        internal bool Repair()
        {
            if (string.IsNullOrEmpty(Id) || !Enum.IsDefined(typeof(DuaTime), Time) || !Enum.IsDefined(typeof(PrayerId), Prayer)) return false;
            Entries = (Entries ?? new List<DuaEntry>()).Where(entry => entry?.Dua != null).GroupBy(entry => entry.Dua).Select(same => same.First()).ToList();
            return true;
        }
    }

    /// <summary>The clock in Kosovo and the prayers of one day, to know which moment it is.</summary>
    internal sealed class DuaClock
    {
        private readonly int[] prayers;

        public DuaClock(DateTime now, City city)
        {
            Now = MinuteOf(now);
            prayers = PrayerTimes.For(now, city).Select(prayer => MinuteOf(prayer.At)).ToArray();
        }

        /// <summary>Minutes since midnight.</summary>
        public int Now { get; }

        /// <summary>When it comes. A moment of every prayer stands in the middle of the day, by its second one.</summary>
        public int TimeOf(DuaMoment moment) => moment.Time == DuaTime.EveryPrayer ? TimesOf(moment)[1] : TimesOf(moment)[0];

        public string TextOf(DuaMoment moment) => moment.Time == DuaTime.EveryPrayer ? moment.Relation : Text(TimeOf(moment));

        public IEnumerable<DuaMoment> InOrder(IEnumerable<DuaMoment> moments) => moments.OrderBy(TimeOf);

        /// <summary>The one that came last, or the first of the day while none has come yet.</summary>
        public DuaMoment Current(IEnumerable<DuaMoment> moments)
        {
            DuaMoment[] all = InOrder(moments).ToArray();
            return all
                .SelectMany(moment => TimesOf(moment).Select(time => new { moment, time }))
                .Where(item => item.time <= Now)
                .OrderBy(item => item.time)
                .LastOrDefault()?.moment ?? all.FirstOrDefault();
        }

        /// <summary>How much of it is due by now, from 0 to 1: after the third prayer it is 3/5.</summary>
        public double PartDue(DuaMoment moment)
        {
            int[] times = TimesOf(moment);
            return (double)times.Count(time => time <= Now) / times.Length;
        }

        /// <summary>When it comes the next time today, or null when it was here for the last time.</summary>
        public int? NextOf(DuaMoment moment) => TimesOf(moment).Where(time => time > Now).Select(time => (int?)time).Min();

        public static string Text(int minutes) => $"{minutes / 60:00}:{minutes % 60:00}";

        /// <summary>Every time it comes today, in minutes since midnight.</summary>
        public int[] TimesOf(DuaMoment moment)
        {
            switch (moment.Time)
            {
                case DuaTime.Clock: return new[] { moment.Minutes };
                case DuaTime.Prayer: return new[] { Near(prayers[(int)moment.Prayer]) };
                default: return prayers.Select(Near).ToArray();
            }

            int Near(int prayer) => Math.Max(0, Math.Min(DuaMoment.DayMinutes - 1, prayer + moment.Minutes));
        }

        private static int MinuteOf(DateTime utc) => (int)PrayerTimes.Local(utc).TimeOfDay.TotalMinutes;
    }
}
