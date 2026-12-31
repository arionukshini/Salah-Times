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

    /// <summary>What one device knows about the days: what was said on it today, and the days before.</summary>
    [DataContract]
    internal sealed class DuaShare
    {
        [DataMember(Name = "day")] public string Day;
        [DataMember(Name = "done")] public Dictionary<string, int> Said;
        [DataMember(Name = "run")] public int Run;
        [DataMember(Name = "runDay")] public string RunDay;
        [DataMember(Name = "days")] public List<DuaDay> Days;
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
    /// everything was said. Each day in Kosovo starts empty. With other devices in sync, what was said there counts too.
    /// </summary>
    [DataContract]
    internal sealed class DailyDuas
    {
        private const string DayFormat = "yyyy-MM-dd";
        private const int DaysKept = 30;

        private static readonly string FilePath = Folders.File("duas.json");
        private static DailyDuas current;

        [DataMember(Name = "moments")] private List<DuaMoment> moments;
        [DataMember(Name = "planned")] private long planned; // when that was, in ms since 1970, or 0 when it is the usual plan
        [DataMember(Name = "day")] private string day;
        [DataMember(Name = "done")] private Dictionary<string, int> said; // "moment/dua" and how many times today, on this device
        [DataMember(Name = "run")] private int run; // days in a row, up to runDay
        [DataMember(Name = "runDay")] private string runDay; // the last day before today that was complete
        [DataMember(Name = "days")] private List<DuaDay> days; // before today, the oldest first
        [DataMember(Name = "others")] private List<DuaShare> others; // the other devices

        private bool editing;
        private bool waiting; // a newer plan came in the meantime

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
        public int Streak => (Run.Day == Before(day) ? Run.Days : 0) + (Complete ? 1 : 0);

        /// <summary>The plan is open to be changed, so another one may not come in between. It is asked for again afterwards.</summary>
        public bool Editing
        {
            get => editing;
            set
            {
                if (editing && !value && waiting) DeviceSync.Current.Go();
                editing = value;
                waiting = false;
            }
        }

        /// <summary>The plan as it is sent to the other devices.</summary>
        public Stamp Plan => new Stamp { Value = Json.Text(moments), At = planned };

        /// <summary>What this device knows, for the others.</summary>
        public DuaShare Share => new DuaShare { Day = day, Said = new Dictionary<string, int>(said), Run = run, RunDay = runDay, Days = days.ToList() };

        /// <summary>Days in a row up to a day, from the device that has seen the most of them.</summary>
        private (int Days, string Day) Run => others.Select(other => (Days: other.Run, Day: other.RunDay)).Concat(new[] { (Days: run, Day: runDay) })
            .OrderBy(item => item.Day, StringComparer.Ordinal).ThenBy(item => item.Days).Last();

        private DuaDay Today => new DuaDay { Day = day, Done = Done, Total = Total };

        /// <summary>Called with the clock. Starts a new day when it is one.</summary>
        public void Turn(DateTime now)
        {
            string today = PrayerTimes.Local(now).ToString(DayFormat, CultureInfo.InvariantCulture);
            if (today == day) return;
            Close(Today);
            day = today;
            said.Clear();
            Write();
            Changed?.Invoke();
        }

        public int DoneOf(DuaMoment moment, DuaEntry entry)
        {
            string key = Key(moment, entry);
            said.TryGetValue(key, out int times);
            return Math.Max(0, Math.Min(entry.Times, times + SaidElsewhere(key)));
        }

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
            Set(Key(moment, entry), Math.Max(0, Math.Min(entry.Times, DoneOf(moment, entry) + more)));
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
                yield return new KeyValuePair<DateTime, DuaDay>(date, back == 0 ? Today
                    : others.SelectMany(other => other.Days).Concat(days).Where(item => item.Day == name).OrderBy(item => item.Share).LastOrDefault() ?? new DuaDay());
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
            Set(Key(to, entry), times);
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
            planned = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            Save();
            PlanChanged?.Invoke();
        }

        /// <summary>What the other devices have said, and their plan when it is newer. False when the plan has to wait.</summary>
        public bool Take(Stamp plan, List<DuaShare> newest)
        {
            others = Repair(newest);
            List<DuaMoment> next = plan?.At > planned ? Json.Parse<List<DuaMoment>>(plan.Value) : null;
            if (next != null && !Editing)
            {
                moments = Repair(next);
                planned = plan.At;
            }
            Write();
            if (next != null && !Editing) PlanChanged?.Invoke();
            Changed?.Invoke();
            waiting = next != null && Editing;
            return !waiting;
        }

        private void Save()
        {
            Write();
            DeviceSync.Current.Soon();
        }

        private void Write() => Json.SaveSafely(FilePath, this);

        private int SaidElsewhere(string key) => others.Where(other => other.Day == day).Sum(other => other.Said.TryGetValue(key, out int times) ? times : 0);

        /// <summary>So many times on all devices together. Below zero here when something is taken back that was said elsewhere.</summary>
        private void Set(string key, int times)
        {
            int own = times - SaidElsewhere(key);
            if (own == 0) said.Remove(key);
            else said[key] = own;
        }

        /// <summary>Puts a day into the history, and counts it when it was complete.</summary>
        private void Close(DuaDay last)
        {
            if (Read(last.Day) == null) return;
            if (last.Complete)
            {
                run = (Run.Day == Before(last.Day) ? Run.Days : 0) + 1;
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
            daily.moments = Repair(daily.moments);
            daily.said = daily.said ?? new Dictionary<string, int>();
            daily.days = Repair(daily.days);
            daily.run = Math.Max(0, daily.run);
            daily.others = Repair(daily.others);
            // Before there was a sync nobody wrote down when the plan was made. It counts more than the usual one.
            if (daily.planned == 0 && Json.Text(daily.moments) != Json.Text(MakeDefault())) daily.planned = 1;
            return daily;
        }

        private static List<DuaMoment> Repair(List<DuaMoment> moments) =>
            moments.Where(moment => moment?.Repair() == true).GroupBy(moment => moment.Id).Select(same => same.First()).ToList();

        private static List<DuaDay> Repair(List<DuaDay> days) => (days ?? new List<DuaDay>()).Where(item => Read(item?.Day) != null).ToList();

        private static List<DuaShare> Repair(List<DuaShare> shares) => (shares ?? new List<DuaShare>()).Where(share => share != null).Select(share =>
        {
            share.Said = share.Said ?? new Dictionary<string, int>();
            share.Days = Repair(share.Days);
            return share;
        }).ToList();

        [OnDeserializing]
        private void SetEmpty(StreamingContext context)
        {
            said = new Dictionary<string, int>();
            days = new List<DuaDay>();
            others = new List<DuaShare>();
        }

        private static string UsualMoment(Dua dua)
        {
            switch (dua.Category)
            {
                case "morning": return "fajr";
                case "night": return "evening";
                case "prayer": return "prayer";
                case "sleep": return "sleep";
                case "dhikr":
                case "hardship":
                case "quran": return "dhikr";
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
