using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    /// <summary>What the reading was, and the day it adds to the ones in a row.</summary>
    public partial class QuranFinish : UserControl
    {
        public QuranFinish()
        {
            InitializeComponent();
            Continue.Click += (sender, args) => Closed?.Invoke();
        }

        public event Action Closed;

        /// <param name="newDay">This reading was the first one of today, so it made the row one day longer.</param>
        internal void Show(ReadingDay session, bool newDay)
        {
            ReaderTheme theme = ReaderTheme.Chosen;
            Glow.Fill = theme.Glow(false);
            Halo.Fill = Continue.Background = theme.Color.Brush();

            ReadingLog log = ReadingLog.Current;
            int goal = ReaderSettings.Current.Goal, streak = log.Streak, left = goal - log.Today.Verses;
            Praise.Text = left <= 0 ? Texts.Say("MashaAllah, e arrite qëllimin e sotëm.", "MashaAllah, you reached today's goal.")
                : Texts.Say($"MashaAllah, lexove sot. Edhe {ReadingWords.Verses(left)} deri te qëllimi.", $"MashaAllah, you read today. {ReadingWords.Verses(left)} to your goal.");
            NewDay.Text = Day(streak);
            OldDay.Text = Day(streak - 1);
            StreakText.Text = streak == 1 ? Texts.Say("Fillimi i mbarë! Kthehu nesër, që të vazhdojë.", "A good start! Come back tomorrow to keep it going.")
                : Texts.Say($"Po lexon {ReadingWords.Days(streak)} radhazi.", $"You have been reading for {ReadingWords.Days(streak)} in a row.");
            Hasanat.Text = ReadingWords.Hasanat(session.Hasanat);
            Verses.Text = session.Verses.ToString();
            Time.Text = ReadingWords.Time(session.Seconds);

            GoalRing.Share = 0;
            GoalRing.Animate(Ring.ShareProperty, Math.Min(1, (double)log.Today.Verses / goal), 1100, 0, 200);
            var grow = new ScaleTransform(0.7, 0.7);
            Badge.RenderTransform = grow;
            grow.Animate(ScaleTransform.ScaleXProperty, 1, Motion.Slow);
            grow.Animate(ScaleTransform.ScaleYProperty, 1, Motion.Slow);
            if (newDay)
            {
                Roll(OldDay, 0, -60, 1, 0, 700);
                Roll(NewDay, 60, 0, 0, 1, 700);
                Paper.Throw();
            }
            else
            {
                OldDay.BeginAnimation(OpacityProperty, null);
                Roll(NewDay, 0, 0, 0, 1, 0);
            }
            Continue.Focus();
        }

        private static string Day(int number) => Texts.Say("Dita ", "Day ") + number;

        private static void Roll(TextBlock text, double from, double to, double fromOpacity, double toOpacity, int delay)
        {
            var move = new TranslateTransform(0, from);
            text.RenderTransform = move;
            move.Animate(TranslateTransform.YProperty, to, Motion.Slow, from, delay);
            text.Opacity = fromOpacity;
            text.Animate(OpacityProperty, toOpacity, Motion.Slow, fromOpacity, delay);
        }
    }
}
