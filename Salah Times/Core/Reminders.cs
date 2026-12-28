using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Threading;

namespace SalahTimes.Core
{
    /// <summary>Waits for the next prayer or dua and says when a notification is due.</summary>
    internal sealed class Reminders
    {
        // After the laptop wakes up, something older than this is no longer worth showing.
        private static readonly TimeSpan TooLate = TimeSpan.FromMinutes(3);
        private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(20);

        private readonly AppSettings settings;
        private readonly Action<string, string> notify;
        private readonly Action<DateTime> ticked;
        private readonly DispatcherTimer timer = new DispatcherTimer(DispatcherPriority.Normal);
        private DateTime checkedUntil = DateTime.UtcNow;

        public Reminders(AppSettings settings, Action<string, string> notify, Action<DateTime> ticked)
        {
            this.settings = settings;
            this.notify = notify;
            this.ticked = ticked;
            timer.Tick += (sender, args) => Check();
        }

        /// <summary>Also called after a setting changes, so the wait is planned again.</summary>
        public void Check()
        {
            DateTime now = DateTime.UtcNow;
            DailyDuas.Current.Turn(now);
            List<Reminder> all = Plan(now, settings).Concat(PlanDuas(now, settings.City, DailyDuas.Current)).ToList();
            foreach (Reminder reminder in all.Where(item => item.Due > checkedUntil && item.Due <= now && now - item.Due < TooLate))
            {
                notify(reminder.Title, reminder.Text);
            }
            checkedUntil = now;
            ticked(now);

            // Short waits survive sleep and clock changes; the last one ends right on time.
            TimeSpan wait = all.Where(item => item.Due > now).Select(item => item.Due - now).DefaultIfEmpty(LongestWait).Min();
            timer.Interval = wait < LongestWait ? wait + TimeSpan.FromMilliseconds(20) : LongestWait;
            timer.Start();
        }

        internal static List<Reminder> Plan(DateTime now, AppSettings settings)
        {
            var reminders = new List<Reminder>();
            foreach (Prayer prayer in PrayerTimes.For(now, settings.City).Concat(PrayerTimes.For(now, settings.City, 1)))
            {
                string place = PrayerTimes.ClockIn(prayer.At, settings.City);
                if (settings.NotifyAtTime)
                {
                    reminders.Add(new Reminder { Due = prayer.At, Title = Texts.Say($"Hyri koha e {PrayerTimes.Of(prayer.Id)}", $"It is time for {prayer.Name}"), Text = place });
                }
                if (settings.NotifyBefore)
                {
                    reminders.Add(new Reminder
                    {
                        Due = prayer.At.AddMinutes(-settings.BeforeMinutes),
                        Title = Texts.Say($"{prayer.Name} pas {settings.BeforeMinutes} minutash", $"{prayer.Name} in {settings.BeforeMinutes} minutes"),
                        Text = Texts.Say("Koha hyn në ", "The time begins at ") + place
                    });
                }
            }
            return reminders;
        }

        /// <summary>The moments with a bell, when something in them was not said yet.</summary>
        internal static IEnumerable<Reminder> PlanDuas(DateTime now, City city, DailyDuas daily)
        {
            DateTime local = PrayerTimes.Local(now), midnight = now - local.TimeOfDay;
            var clock = new DuaClock(now, city);
            foreach (DuaMoment moment in daily.Moments.Where(moment => moment.Remind))
            {
                int[] times = clock.TimesOf(moment);
                for (int i = 0; i < times.Length; i++)
                {
                    double part = (double)(i + 1) / times.Length;
                    string[] left = moment.Entries.Where(entry => daily.DoneOf(moment, entry) < (int)Math.Ceiling(entry.Times * part)).Select(entry => entry.Dua.Name).ToArray();
                    if (left.Length == 0) continue;
                    yield return new Reminder { Due = midnight.AddMinutes(times[i]), Title = moment.Name, Text = string.Join(", ", left.Take(3)) + (left.Length > 3 ? "…" : "") };
                }
            }
        }

        internal sealed class Reminder
        {
            public DateTime Due;
            public string Title;
            public string Text;
        }
    }
}
