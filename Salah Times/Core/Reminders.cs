using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Threading;

namespace SalahTimes.Core
{
    /// <summary>Waits for the next prayer and says when a notification is due.</summary>
    internal sealed class Reminders
    {
        // After the laptop wakes up, something older than this is no longer worth showing.
        private static readonly TimeSpan TooLate = TimeSpan.FromMinutes(3);
        private static readonly TimeSpan LongestWait = TimeSpan.FromSeconds(20);

        private static readonly Dictionary<PrayerId, string> OfPrayer = new Dictionary<PrayerId, string>
        {
            { PrayerId.Sabahu, "sabahut" },
            { PrayerId.Dreka, "drekës" },
            { PrayerId.Ikindia, "ikindisë" },
            { PrayerId.Akshami, "akshamit" },
            { PrayerId.Jacia, "jacisë" }
        };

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
            List<Reminder> all = Plan(now, settings);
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
                string place = $"{PrayerTimes.Clock(prayer.At)}, {settings.City}";
                if (settings.NotifyAtTime)
                {
                    reminders.Add(new Reminder { Due = prayer.At, Title = $"Hyri koha e {OfPrayer[prayer.Id]}", Text = place });
                }
                if (settings.NotifyBefore)
                {
                    reminders.Add(new Reminder
                    {
                        Due = prayer.At.AddMinutes(-settings.BeforeMinutes),
                        Title = $"{prayer.Name} pas {settings.BeforeMinutes} minutash",
                        Text = "Koha hyn në " + place
                    });
                }
            }
            return reminders;
        }

        internal sealed class Reminder
        {
            public DateTime Due;
            public string Title;
            public string Text;
        }
    }
}
