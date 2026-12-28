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
            Verses += other.Verses;
            Hasanat += other.Hasanat;
            Seconds += other.Seconds;
            Pages += other.Pages;
        }
    }

    /// <summary>Counts verses, hasanat, pages and time, and the days in a row.</summary>
    [DataContract]
    internal sealed class ReadingLog
    {
        private static readonly string FilePath = Folders.File("reading.json");
        private static ReadingLog current;

        [DataMember(Name = "days")] private Dictionary<string, ReadingDay> days;

        private HashSet<int> read; // today. Going back and forth does not count a verse again
        private string readOn;

        private ReadingLog() => days = new Dictionary<string, ReadingDay>();

        public static ReadingLog Current => current ?? (current = Load());

        /// <summary>The day in Kosovo, like everywhere in the app.</summary>
        public static DateTime Date => PrayerTimes.Local(DateTime.UtcNow).Date;

        public ReadingDay Today => On(Date) ?? new ReadingDay();

        public ReadingDay On(DateTime date) => days.TryGetValue(Key(date), out ReadingDay day) ? day : null;

        /// <summary>Everything since that day.</summary>
        public ReadingDay Since(DateTime first)
        {
            var sum = new ReadingDay();
            string key = Key(first);
            foreach (KeyValuePair<string, ReadingDay> day in days.Where(day => string.CompareOrdinal(day.Key, key) >= 0)) sum.Add(day.Value);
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

        public bool WasRead(DateTime date) => On(date)?.Verses > 0;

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

        public void Save() => Json.Save(FilePath, this);

        private ReadingDay Open()
        {
            string key = Key(Date);
            if (!days.TryGetValue(key, out ReadingDay day)) days.Add(key, day = new ReadingDay());
            return day;
        }

        private static ReadingLog Load()
        {
            ReadingLog log = Json.Load<ReadingLog>(FilePath);
            return log?.days == null ? new ReadingLog() : log;
        }

        private static string Key(DateTime date) => date.ToString("yyyy'-'MM'-'dd");
    }
}
