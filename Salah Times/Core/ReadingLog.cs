using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace SalahTimes.Core
{
    /// <summary>What was read on one day, or on many of them together.</summary>
    [DataContract]
    internal sealed class ReadingDay
    {
        [DataMember(Name = "verses")] public int Verses;
        [DataMember(Name = "hasanat")] public long Hasanat;
        [DataMember(Name = "seconds")] public int Seconds;
        [DataMember(Name = "pages")] public int Pages;
        [DataMember(Name = "goal")] public bool Goal; // it was reached, with the goal of that day

        public void Add(ReadingDay other)
        {
            if (other == null) return;
            Goal |= other.Goal;
            Verses += other.Verses;
            Hasanat += other.Hasanat;
            Seconds += other.Seconds;
            Pages += other.Pages;
        }

        public ReadingDay Copy()
        {
            var copy = new ReadingDay();
            copy.Add(this);
            return copy;
        }
    }

    /// <summary>Counts verses, hasanat, pages and time, and the days in a row.</summary>
    [DataContract]
    internal sealed class ReadingLog
    {
        private static readonly string FilePath = Folders.File("reading.json");
        private static ReadingLog current;

        [DataMember(Name = "days")] private Dictionary<string, ReadingDay> days; // read on this computer
        [DataMember(Name = "others")] private Dictionary<string, ReadingDay> others; // and on the devices it is in sync with

        private HashSet<int> read; // today. Going back and forth does not count a verse again
        private string readOn;

        private ReadingLog()
        {
            days = new Dictionary<string, ReadingDay>();
            others = new Dictionary<string, ReadingDay>();
        }

        public static ReadingLog Current => current ?? (current = Load());

        /// <summary>The day in Kosovo, like everywhere in the app.</summary>
        public static DateTime Date => PrayerTimes.Local(DateTime.UtcNow).Date;

        public ReadingDay Today => On(Date);

        /// <summary>On all devices together.</summary>
        public ReadingDay On(DateTime date)
        {
            string key = Key(date);
            var sum = new ReadingDay();
            if (days.TryGetValue(key, out ReadingDay own)) sum.Add(own);
            if (others.TryGetValue(key, out ReadingDay other)) sum.Add(other);
            return sum;
        }

        /// <summary>Everything since that day.</summary>
        public ReadingDay Since(DateTime first)
        {
            var sum = new ReadingDay();
            string key = Key(first);
            foreach (KeyValuePair<string, ReadingDay> day in days.Concat(others).Where(day => string.CompareOrdinal(day.Key, key) >= 0)) sum.Add(day.Value);
            return sum;
        }

        /// <summary>Days in a row on which something was read. Today still has time, so it does not end them.</summary>
        public int Streak
        {
            get
            {
                DateTime date = Date;
                int count = WasRead(date) ? 1 : 0;
                for (date = date.AddDays(-1); WasRead(date); date = date.AddDays(-1)) count++;
                return count;
            }
        }

        public bool WasRead(DateTime date) => On(date).Verses > 0;

        /// <summary>False when it was counted today already.</summary>
        public bool Add(Verse verse, int goal)
        {
            string key = Key(Date);
            if (readOn != key)
            {
                readOn = key;
                read = new HashSet<int>();
            }
            if (!read.Add(verse.Index)) return false;
            ReadingDay day = Open();
            day.Verses++;
            day.Hasanat += verse.Hasanat;
            if (verse.EndsPage) day.Pages++;
            CheckGoal(goal);
            Save();
            return true;
        }

        public void AddSecond() => Open().Seconds++;

        /// <summary>Also when a smaller goal was chosen in the meantime.</summary>
        public void CheckGoal(int goal)
        {
            if (Today.Verses >= goal) Open().Goal = true;
        }

        public void Save()
        {
            Write();
            DeviceSync.Current.Soon();
        }

        /// <summary>What was read on this computer, from this day on.</summary>
        public Dictionary<string, ReadingDay> Own(string first) =>
            days.Where(day => string.CompareOrdinal(day.Key, first) >= 0).ToDictionary(day => day.Key, day => day.Value);

        /// <summary>What the other devices have read by now.</summary>
        public void SetOthers(Dictionary<string, ReadingDay> newest)
        {
            others = newest;
            Write();
        }

        private void Write() => Json.SaveSafely(FilePath, this);

        private ReadingDay Open()
        {
            string key = Key(Date);
            if (!days.TryGetValue(key, out ReadingDay day)) days.Add(key, day = new ReadingDay());
            return day;
        }

        private static ReadingLog Load()
        {
            ReadingLog log = Json.Load<ReadingLog>(FilePath);
            if (log?.days == null) return new ReadingLog();
            log.others = log.others ?? new Dictionary<string, ReadingDay>();
            return log;
        }

        public static string Key(DateTime date) => date.ToString("yyyy'-'MM'-'dd");
    }
}
