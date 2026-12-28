using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.Serialization;

namespace SalahTimes.Core
{
    /// <summary>One day of the history: how many were said, of how many.</summary>
    [DataContract]
    internal sealed class DuaDay
    {
        [DataMember(Name = "day")] public string Day;
        [DataMember(Name = "done")] public int Done;
        [DataMember(Name = "of")] public int Total;

        public bool Complete => Total > 0 && Done >= Total;
        public double Share => Total <= 0 ? 0 : Math.Max(0, Math.Min(1, (double)Done / Total));
    }

    /// <summary>One dua at its place in the day.</summary>
    internal sealed class DuaSpot
    {
        public DuaSpot(DuaMoment moment, DuaEntry entry)
        {
            Moment = moment;
            Entry = entry;
        }

        public DuaMoment Moment { get; }
        public DuaEntry Entry { get; }

        public bool Is(DuaSpot other) => other != null && other.Moment == Moment && other.Entry == Entry;
    }

    /// <summary>
    /// The daily rundown: the moments the user chose, what was said today, and for how many days in a row
    /// everything was said. Each day in Kosovo starts empty.
    /// </summary>
    [DataContract]
    internal sealed class DailyDuas
    {
        private const string DayFormat = "yyyy-MM-dd";
        private const int DaysKept = 30;

        private static readonly string FilePath = Folders.File("duas.json");
        private static DailyDuas current;

        [DataMember(Name = "moments")] private List<DuaMoment> moments;
        [DataMember(Name = "day")] private string day;
        [DataMember(Name = "done")] private Dictionary<string, int> said; // "moment/dua" and how many times today
        [DataMember(Name = "run")] private int run; // days in a row, up to runDay
        [DataMember(Name = "runDay")] private string runDay; // the last day before today that was complete
        [DataMember(Name = "days")] private List<DuaDay> days; // before today, the oldest first

        private DailyDuas()
        {
            SetEmpty(default);
            moments = MakeDefault();
        }

        /// <summary>Something was said or taken back, or a new day began.</summary>
        public event Action Changed;

        /// <summary>There are other moments or duas in it now.</summary>
        public event Action PlanChanged;

        public static DailyDuas Current => current ?? (current = Load());

        public IReadOnlyList<DuaMoment> Moments => moments;

        public int Total => moments.Sum(moment => moment.Entries.Sum(entry => entry.Times));

        public int Done => moments.Sum(DoneIn);

        public bool Complete => Today.Complete;

        /// <summary>Today counts as soon as it is complete. Until then the days before it still stand.</summary>
        public int Streak => (runDay == Before(day) ? run : 0) + (Complete ? 1 : 0);

        private DuaDay Today => new DuaDay { Day = day, Done = Done, Total = Total };

        /// <summary>Called with the clock. Starts a new day when it is one.</summary>
        public void Turn(DateTime now)
        {
            string today = PrayerTimes.Local(now).ToString(DayFormat, CultureInfo.InvariantCulture);
            if (today == day) return;
            Close(Today);
            day = today;
            said.Clear();
            Save();
            Changed?.Invoke();
        }

        public int DoneOf(DuaMoment moment, DuaEntry entry) =>
            said.TryGetValue(Key(moment, entry), out int times) ? Math.Max(0, Math.Min(entry.Times, times)) : 0;

        public int DoneIn(DuaMoment moment) => moment.Entries.Sum(entry => DoneOf(moment, entry));

        public bool IsDone(DuaMoment moment, DuaEntry entry) => DoneOf(moment, entry) >= entry.Times;

        public bool IsDone(DuaMoment moment) => moment.Entries.All(entry => IsDone(moment, entry));

        /// <summary>
        /// What can be said now: the moment it is, then what was missed earlier today. After the third prayer
        /// a dua of every prayer is only due three times.
        /// </summary>
        public IEnumerable<DuaSpot> Due(DuaClock clock)
        {
            DuaMoment now = Now(clock);
            return clock.InOrder(moments)
                .OrderByDescending(moment => moment == now)
                .SelectMany(moment => moment.Entries
                    .Where(entry => DoneOf(moment, entry) < (int)Math.Ceiling(entry.Times * clock.PartDue(moment)))
                    .Select(entry => new DuaSpot(moment, entry)));
        }

        /// <summary>The moment it is. One without duas is passed over, and null means that there are none at all.</summary>
        public DuaMoment Now(DuaClock clock) => clock.Current(moments.Where(moment => moment.Entries.Count > 0));

        /// <summary>The next moment that still has something to say, or null.</summary>
        public DuaMoment Upcoming(DuaClock clock) => moments
            .Where(moment => clock.NextOf(moment) != null && !IsDone(moment))
            .OrderBy(clock.NextOf)
            .FirstOrDefault();

        /// <summary>One more time, or with -1 one time less.</summary>
        public void Say(DuaMoment moment, DuaEntry entry, int more = 1)
        {
            int times = Math.Max(0, Math.Min(entry.Times, DoneOf(moment, entry) + more));
            if (times == 0) said.Remove(Key(moment, entry));
            else said[Key(moment, entry)] = times;
            Save();
            Changed?.Invoke();
        }

        /// <summary>The last seven days with today at the end. Days without the app are empty.</summary>
        public IEnumerable<KeyValuePair<DateTime, DuaDay>> Week()
        {
            DateTime today = Read(day) ?? DateTime.Today;
            for (int back = 6; back >= 0; back--)
            {
                DateTime date = today.AddDays(-back);
                string name = date.ToString(DayFormat, CultureInfo.InvariantCulture);
                yield return new KeyValuePair<DateTime, DuaDay>(date, back == 0 ? Today : days.LastOrDefault(item => item.Day == name) ?? new DuaDay());
            }
        }

        public DuaMoment MomentOf(Dua dua) => moments.FirstOrDefault(moment => moment.Entries.Any(entry => entry.Dua == dua));

        /// <summary>Puts it where it belongs, or else in the first moment there is.</summary>
        public void Add(Dua dua)
        {
            List<DuaMoment> usual = MakeDefault();
            string place = usual.FirstOrDefault(moment => moment.Entries.Any(entry => entry.Dua == dua))?.Id ?? UsualMoment(dua);
            DuaMoment home = moments.FirstOrDefault(moment => moment.Id == place) ?? moments.FirstOrDefault();
            if (home == null)
            {
                home = usual.First(moment => moment.Id == place);
                home.Entries.Clear();
                moments.Add(home);
            }
            home.Entries.Add(new DuaEntry(dua, home.UsualTimes));
            Keep();
        }

        /// <summary>Takes it out of every moment.</summary>
        public void Remove(Dua dua)
        {
            foreach (DuaMoment moment in moments) moment.Entries.RemoveAll(entry => entry.Dua == dua);
            Keep();
        }

        public DuaMoment AddMoment(int minutes)
        {
            var moment = new DuaMoment(Guid.NewGuid().ToString("N").Substring(0, 8), DuaTime.Clock, minutes);
            moments.Add(moment);
            Keep();
            return moment;
        }

        public void RemoveMoment(DuaMoment moment)
        {
            moments.Remove(moment);
            Keep();
        }

        /// <summary>Moves a dua to another moment. What was already said today goes with it.</summary>
        public void Move(DuaEntry entry, DuaMoment from, DuaMoment to, int place)
        {
            int times = DoneOf(from, entry);
            from.Entries.Remove(entry);
            said.Remove(Key(from, entry));
            // It may be there already.
            to.Entries.RemoveAll(other => other.Dua == entry.Dua);
            to.Entries.Insert(Math.Max(0, Math.Min(to.Entries.Count, place)), entry);
            if (times > 0) said[Key(to, entry)] = times;
            Keep();
        }

        /// <summary>Back to the plan it came with. What was said today stays where it still fits.</summary>
        public void Reset()
        {
            moments = MakeDefault();
            Keep();
        }

        /// <summary>The plan was changed: saves it and tells the pages.</summary>
        public void Keep()
        {
            Save();
            PlanChanged?.Invoke();
        }

        private void Save() => Json.Save(FilePath, this);

        /// <summary>Puts a day into the history, and counts it when it was complete.</summary>
        private void Close(DuaDay last)
        {
            if (Read(last.Day) == null) return;
            if (last.Complete)
            {
                run = (runDay == Before(last.Day) ? run : 0) + 1;
                runDay = last.Day;
            }
            days.RemoveAll(item => item.Day == last.Day);
            days.Add(last);
            if (days.Count > DaysKept) days.RemoveRange(0, days.Count - DaysKept);
        }

        private static string Key(DuaMoment moment, DuaEntry entry) => moment.Id + "/" + entry.Dua.Id;

        private static DateTime? Read(string text) =>
            DateTime.TryParseExact(text, DayFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date) ? date : (DateTime?)null;

        private static string Before(string text) => Read(text)?.AddDays(-1).ToString(DayFormat, CultureInfo.InvariantCulture) ?? "";

        /// <summary>The plan that comes with the app when there is no file, or none that can be read.</summary>
        private static DailyDuas Load()
        {
            DailyDuas daily = Json.Load<DailyDuas>(FilePath);
            if (daily?.moments == null) return new DailyDuas();
            daily.moments = daily.moments.Where(moment => moment?.Repair() == true).GroupBy(moment => moment.Id).Select(same => same.First()).ToList();
            daily.said = daily.said ?? new Dictionary<string, int>();
            daily.days = (daily.days ?? new List<DuaDay>()).Where(item => Read(item?.Day) != null).ToList();
            daily.run = Math.Max(0, daily.run);
            return daily;
        }

        [OnDeserializing]
        private void SetEmpty(StreamingContext context)
        {
            said = new Dictionary<string, int>();
            days = new List<DuaDay>();
        }

        private static string UsualMoment(Dua dua)
        {
            switch (dua.Category)
            {
                case "morning": return "fajr";
                case "night": return "evening";
                case "prayer": return "prayer";
                case "sleep": return "sleep";
                case "dhikr": return "dhikr";
                default: return "leaving";
            }
        }

        private static List<DuaMoment> MakeDefault()
        {
            return new List<DuaMoment>
            {
                Make(new DuaMoment("waking", DuaTime.Prayer, -30), 1, "waking-up"),
                Make(new DuaMoment("fajr", DuaTime.Prayer, 0), 1, "morning-dominion", "sayyid-al-istighfar"),
                Make(new DuaMoment("leaving", DuaTime.Clock, 7 * 60 + 30), 1, "leaving-home"),
                Make(new DuaMoment("prayer", DuaTime.EveryPrayer, 10), 5, "after-salam", "after-every-fard", "tasbih-after-prayer"),
                Make(new DuaMoment("dhikr", DuaTime.Clock, 14 * 60), 1, "two-light-phrases", "la-hawla"),
                Make(new DuaMoment("salawat", DuaTime.Clock, 15 * 60), 1, "salawat-ibrahimiyya"),
                Make(new DuaMoment("home", DuaTime.Clock, 16 * 60), 1, "entering-home"),
                Make(new DuaMoment("evening", DuaTime.Prayer, 15, PrayerId.Akshami), 1, "evening-dominion", "evening-protection"),
                Make(new DuaMoment("sleep", DuaTime.Clock, 22 * 60 + 30), 1, "ayat-al-kursi", "three-quls", "going-to-sleep")
            };

            DuaMoment Make(DuaMoment moment, int times, params string[] duas)
            {
                moment.Entries.AddRange(duas.Select(Duas.Find).Where(dua => dua != null).Select(dua => new DuaEntry(dua, times)));
                return moment;
            }
        }
    }
}
