using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    /// <summary>The duas: six categories, and the daily rundown along the bottom.</summary>
    public partial class DuaPage : UserControl, IClockPage
    {
        private readonly DailyDuas daily = DailyDuas.Current;
        private readonly Button[] cards;
        private FrameworkElement view;
        private DuaClock clock;
        private string shown; // the minute and the city the clock was made for

        public DuaPage()
        {
            InitializeComponent();
            view = Home;

            cards = Duas.Categories.Select(MakeCard).ToArray();
            for (int i = 0; i < cards.Length; i++) ((Panel)Rows.Children[i / 2]).Children.Add(cards[i]);

            Daily.Click += (sender, args) => Open(DailyView);
            CategoryView.Closed += Back;
            DailyView.Closed += Back;
            DailyView.Edited += () => Open(PlanView);
            PlanView.Closed += Back;
            SizeChanged += (sender, args) => Arrange(args.NewSize.Width);
            Loaded += (sender, args) =>
            {
                daily.Changed += ShowDaily;
                daily.PlanChanged += ShowDaily;
            };
            Unloaded += (sender, args) =>
            {
                daily.Changed -= ShowDaily;
                daily.PlanChanged -= ShowDaily;
            };
        }

        public void Update(DateTime now, City city)
        {
            daily.Turn(now);
            string key = city.Name + PrayerTimes.Local(now).ToString("g");
            if (key == shown) return;
            shown = key;
            clock = new DuaClock(now, city);
            DailyView.Follow(clock);
            PlanView.Follow(clock);
            ShowDaily();
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            if (e.Key != Key.Escape || view == Home) return;
            Back();
            e.Handled = true;
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.ChangedButton == MouseButton.XButton1) Back();
        }

        /// <summary>One step: first inside the page that is open, then to the one before it.</summary>
        private void Back()
        {
            if (view == PlanView && PlanView.Back()) return;
            if (view == DailyView && DailyView.Back()) return;
            Open(view == PlanView ? (FrameworkElement)DailyView : Home);
        }

        private void Open(FrameworkElement next)
        {
            if (next == view) return;
            FrameworkElement old = view;
            view = next;
            bool deeper = old == Home || next == PlanView;
            old.IsHitTestVisible = false;
            // One goes before the other comes, so they are never seen through each other.
            Zoom(old, 1, deeper ? 0.98 : 1.01, 1, 0, Motion.Leaving, () =>
            {
                if (view != old) old.Visibility = Visibility.Collapsed;
                if (view != next) return;
                if (next == DailyView) DailyView.Open();
                if (next == PlanView) PlanView.Open();
                next.Visibility = Visibility.Visible;
                next.IsHitTestVisible = true;
                Zoom(next, deeper ? 0.98 : 1.01, 1, 0, 1, Motion.Normal, null);
            });
        }

        private static void Zoom(FrameworkElement element, double fromScale, double toScale, double fromOpacity, double toOpacity, int ms, Action done)
        {
            var scale = new ScaleTransform(fromScale, fromScale);
            element.RenderTransformOrigin = new Point(0.5, 0.5);
            element.RenderTransform = scale;
            scale.Animate(ScaleTransform.ScaleXProperty, toScale, ms);
            scale.Animate(ScaleTransform.ScaleYProperty, toScale, ms);
            element.Animate(OpacityProperty, toOpacity, ms, fromOpacity, done: done);
        }

        private Button MakeCard(DuaCategory category)
        {
            var card = new Button
            {
                Style = (Style)FindResource("DuaCard"),
                DataContext = new Card(category, (Geometry)FindResource(category.Icon))
            };
            card.Click += (sender, args) =>
            {
                CategoryView.Show(category);
                Open(CategoryView);
            };
            return card;
        }

        private void ShowDaily()
        {
            if (clock == null) return;
            Daily.DataContext = new Today(daily, clock);
        }

        private void Arrange(double width)
        {
            bool narrow = width < 700;
            Rows.Gap = narrow ? 10 : 14;
            foreach (GrowPanel row in Rows.Children.OfType<GrowPanel>()) row.Gap = Rows.Gap;
            foreach (Button card in cards.Append(Daily))
            {
                card.Tag = narrow ? "Narrow" : null;
                card.FontSize = narrow ? 17 : width < 1200 ? 21 : 24;
            }
        }

        private sealed class Card
        {
            public Card(DuaCategory category, Geometry icon)
            {
                Title = category.Name;
                Note = category.Duas.Length + Texts.Say(" dua", " duas");
                Arabic = category.Arabic;
                Seed = category.Seed;
                Icon = icon;
            }

            public string Title { get; }
            public string Note { get; }
            public string Arabic { get; }
            public int Seed { get; }
            public Geometry Icon { get; }
        }

        /// <summary>What the wide card says.</summary>
        private sealed class Today
        {
            public Today(DailyDuas daily, DuaClock clock)
            {
                Note = NoteOf(daily, clock);
                Count = $"{daily.Done} {Texts.Say("nga", "of")} {daily.Total}";
                Streak = StreakText(daily.Streak);
                Share = daily.Total == 0 ? 0 : (double)daily.Done / daily.Total;
            }

            public string Title => Texts.Say("Duatë e ditës", "Daily duas");
            public string Note { get; }
            public string Count { get; }
            public string Streak { get; }
            public double Share { get; }

            private static string NoteOf(DailyDuas daily, DuaClock clock)
            {
                if (daily.Total == 0) return Texts.Say("Zgjidh duatë që do t'i thuash çdo ditë", "Choose the duas you want to say every day");
                if (daily.Complete) return Texts.Say("I the të gjitha sot. MashaAllah!", "You said all of them today. MashaAllah!");
                DuaSpot now = daily.Due(clock).FirstOrDefault();
                if (now != null) return $"{Texts.Say("Tani", "Now")}: {now.Moment.Name}, {now.Entry.Dua.Name}";
                DuaMoment next = daily.Upcoming(clock);
                return next == null ? "" : $"{Texts.Say("Më pas", "Next")}: {next.Name}, {DuaClock.Text(clock.NextOf(next).Value)}";
            }
        }

        internal static string StreakText(int days) => days == 1 ? Texts.Say("1 ditë", "1 day") : days + Texts.Say(" ditë", " days");
    }
}
