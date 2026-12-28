using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    /// <summary>
    /// Today: the progress along the top, the moments of the day on the left, and the dua that is open on the
    /// right. In a narrow window the dua lies over the list.
    /// </summary>
    public partial class DuaDailyView : UserControl
    {
        private static readonly string[] AlbanianDays = { "D", "H", "M", "M", "E", "P", "S" };
        private static readonly string[] EnglishDays = { "S", "M", "T", "W", "T", "F", "S" };

        private readonly DailyDuas daily = DailyDuas.Current;
        private readonly DuaText text = new DuaText(0.85, 17, centered: true) { Margin = new Thickness(0, 12, 0, 0) };
        private readonly Dictionary<DuaEntry, int> counted = new Dictionary<DuaEntry, int>(); // taps of the ones that are said many times
        private readonly DispatcherTimer goOn = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
        private readonly List<DuaMomentCard> cards = new List<DuaMomentCard>();
        private DuaClock clock;
        private DuaSpot open;
        private bool narrow;
        private bool stale = true; // the plan was changed since the list was made
        private IReadOnlyList<DuaMoment> filled; // the plan the list was made from. Another device can bring a new one

        public DuaDailyView()
        {
            InitializeComponent();
            Words.Children.Insert(1, text);
            BackButton.Click += (sender, args) => Closed?.Invoke();
            Edit.Click += (sender, args) => Edited?.Invoke();
            CloseReading.Click += (sender, args) => Back();
            Say.Click += (sender, args) => SayOnce();
            AllAtOnce.Click += (sender, args) => Finish();
            Undo.Click += (sender, args) => TakeBack();
            Previous.Click += (sender, args) => Step(-1);
            Next.Click += (sender, args) => Step(1);
            RestGo.Click += (sender, args) => LeaveRest();
            goOn.Tick += (sender, args) => GoOn();
            SizeChanged += (sender, args) => Arrange(args.NewSize.Width);
            Loaded += (sender, args) =>
            {
                daily.Changed += Refresh;
                daily.PlanChanged += PlanChanged;
                if (clock != null && IsVisible) Open();
            };
            Unloaded += (sender, args) =>
            {
                daily.Changed -= Refresh;
                daily.PlanChanged -= PlanChanged;
                goOn.Stop();
            };
        }

        /// <summary>Back to the categories.</summary>
        public event Action Closed;

        /// <summary>The user wants to change the plan.</summary>
        public event Action Edited;

        /// <summary>Called each time it is opened. It begins with what is due now.</summary>
        internal void Open()
        {
            if (stale || filled != daily.Moments)
            {
                open = null;
                Fill();
            }
            DuaMoment now = daily.Now(clock);
            foreach (DuaMomentCard card in cards) card.Open(card.Moment == now, false);
            Choose(daily.Due(clock).FirstOrDefault(), read: false);
            ShowState();
            // Once everything has its place.
            Dispatcher.BeginInvoke(new Action(() => ScrollTo(now)), DispatcherPriority.Loaded);
        }

        /// <summary>To the moment it is now, which is far down in the evening.</summary>
        private void ScrollTo(DuaMoment moment)
        {
            DuaMomentCard card = cards.FirstOrDefault(item => item.Moment == moment);
            double top = card == null ? 0 : card.TranslatePoint(new Point(), List).Y;
            bool fits = card == null || top + card.ActualHeight <= Scroll.ViewportHeight;
            Scroll.ScrollToVerticalOffset(fits ? 0 : top);
        }

        /// <summary>Another minute or another city.</summary>
        internal void Follow(DuaClock now)
        {
            clock = now;
            if (!IsVisible) return;
            ShowState();
            // Something may be due by now.
            if (open == null && !narrow) Choose(daily.Due(clock).FirstOrDefault(), read: false);
        }

        /// <summary>Closes the dua that lies over the list. False when there is none.</summary>
        internal bool Back()
        {
            if (!narrow || Panel.Visibility != Visibility.Visible || daily.Total == 0) return false;
            ShowReading(false);
            return true;
        }

        private void PlanChanged()
        {
            stale = true;
            open = null;
            if (IsVisible) Open(); // it was changed on another device
        }

        private void Fill()
        {
            stale = false;
            filled = daily.Moments;
            counted.Clear();
            List.Children.Clear();
            cards.Clear();
            foreach (DuaMoment moment in clock.InOrder(daily.Moments).Where(moment => moment.Entries.Count > 0))
            {
                var card = new DuaMomentCard(moment, daily);
                card.Chosen += spot => Choose(spot, read: true);
                cards.Add(card);
                List.Children.Add(card);
            }
        }

        private void Refresh()
        {
            if (IsVisible) ShowState();
        }

        /// <summary>Everything that changes with the clock and with what was said.</summary>
        private void ShowState()
        {
            int done = daily.Done, total = daily.Total;
            Bar.Share = total == 0 ? 0 : (double)done / total;
            Count.Text = $"{done} {Texts.Say("nga", "of")} {total}";
            AutomationProperties.SetName(Bar, Count.Text);
            Streak.Content = DuaPage.StreakText(daily.Streak);
            ShowWeek();
            DuaMoment now = daily.Now(clock);
            DuaSpot read = narrow && Panel.Visibility != Visibility.Visible ? null : open;
            foreach (DuaMomentCard card in cards) card.Show(clock, card.Moment == now, read);
            if (open == null) ShowRest();
            else ShowSay();
        }

        private void ShowWeek()
        {
            Week.Children.Clear();
            foreach (KeyValuePair<DateTime, DuaDay> item in daily.Week())
            {
                bool full = item.Value.Complete, today = Week.Children.Count == 6;
                var day = new Grid { Width = 28, Height = 28, Margin = new Thickness(3, 0, 3, 0), ToolTip = $"{item.Key:dd.MM}: {item.Value.Done} {Texts.Say("nga", "of")} {item.Value.Total}" };
                if (full) day.Children.Add(new System.Windows.Shapes.Ellipse { Fill = Palette.Accent.Brush() });
                else day.Children.Add(new Ring { Share = item.Value.Share, Thickness = 2.5, Foreground = Palette.Sky.Brush() });
                day.Children.Add(new TextBlock
                {
                    Text = (Texts.Current.English ? EnglishDays : AlbanianDays)[(int)item.Key.DayOfWeek],
                    FontSize = 12,
                    FontWeight = today ? FontWeights.Bold : FontWeights.Medium,
                    Foreground = (full || today ? Colors.White : Palette.Faint).Brush(),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                });
                Week.Children.Add(day);
            }
        }

        /// <summary>Opens a dua to read, or with null the page that says what comes next.</summary>
        private void Choose(DuaSpot spot, bool read)
        {
            goOn.Stop();
            bool other = spot != null && !spot.Is(open);
            open = spot;
            Reading.Visibility = spot == null ? Visibility.Collapsed : Visibility.Visible;
            Rest.Visibility = spot == null ? Visibility.Visible : Visibility.Collapsed;
            if (other)
            {
                Dua dua = spot.Entry.Dua;
                DuaName.Text = dua.Name;
                text.Show(dua);
                When.Text = dua.When;
                When.Visibility = dua.When.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
                Words.Children.RemoveRange(3, Words.Children.Count - 3);
                Button source = DuaCard.MakeSource(dua);
                source.HorizontalAlignment = HorizontalAlignment.Center;
                source.Margin = new Thickness(8, 12, 0, 0);
                Words.Children.Add(source);
                WordsScroll.ScrollToTop();
                Words.Enter(y: 14, ms: Motion.Normal);
                foreach (DuaMomentCard card in cards.Where(card => card.Moment == spot.Moment)) card.Open(true, true);
            }
            ShowReading(narrow && read);
            ShowState();
            if (spot != null && read) Say.Focus();
        }

        /// <summary>
        /// Who gets the room: side by side, or one of the two in a narrow window. An empty plan has no list.
        /// </summary>
        private void ShowReading(bool read)
        {
            bool empty = daily.Total == 0;
            bool shown = !narrow || read || empty;
            Grid.SetColumn(Panel, narrow || empty ? 0 : 1);
            Grid.SetColumnSpan(Panel, empty ? 2 : 1);
            Panel.Margin = new Thickness(narrow || empty ? 0 : 16, 10, 0, 20);
            Count.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
            ListBox.Visibility = empty || narrow && shown ? Visibility.Collapsed : Visibility.Visible;
            CloseReading.Visibility = narrow ? Visibility.Visible : Visibility.Collapsed;
            if (shown && Panel.Visibility != Visibility.Visible) Panel.Enter();
            Panel.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
        }

        private void ShowSay()
        {
            int times = daily.DoneOf(open.Moment, open.Entry), of = open.Entry.Times, count = open.Entry.Dua.Count;
            bool done = times >= of;
            counted.TryGetValue(open.Entry, out int taps);

            string place = narrow ? open.Moment.Name : $"{open.Moment.Name}, {clock.TextOf(open.Moment)}";
            Place.Text = of > 1 ? $"{place}  ·  {times} {Texts.Say("nga", "of")} {of}" : place;
            Undo.Visibility = times > 0 || taps > 0 ? Visibility.Visible : Visibility.Collapsed;
            AllAtOnce.Visibility = !done && count > 1 ? Visibility.Visible : Visibility.Collapsed;
            SayIcon.Visibility = !done && count > 1 ? Visibility.Collapsed : Visibility.Visible;
            SayText.Text = goOn.IsEnabled ? Texts.Say("U krye", "Done")
                : done ? Texts.Say("U krye. Vazhdo", "Done. Go on")
                : count > 1 ? open.Entry.Dua.Progress(taps)
                : Texts.Say("E thashë", "I said it");
            AutomationProperties.SetName(Say, SayText.Text);
            double share = done || count == 1 || goOn.IsEnabled ? 1 : (double)taps / count;
            SayShare.Animate(ScaleTransform.ScaleXProperty, share, Motion.Quick);
        }

        private void SayOnce()
        {
            if (open == null || goOn.IsEnabled) return;
            if (daily.IsDone(open.Moment, open.Entry))
            {
                GoOn();
                return;
            }
            counted.TryGetValue(open.Entry, out int taps);
            if (++taps >= open.Entry.Dua.Count)
            {
                Finish();
                return;
            }
            counted[open.Entry] = taps;
            ShowSay();
        }

        private void Finish()
        {
            if (open == null || goOn.IsEnabled) return;
            counted.Remove(open.Entry);
            // A short moment to see that it counted, before the next one comes.
            goOn.Start();
            daily.Say(open.Moment, open.Entry);
        }

        private void TakeBack()
        {
            goOn.Stop();
            if (counted.Remove(open.Entry)) ShowSay();
            else daily.Say(open.Moment, open.Entry, -1);
        }

        /// <summary>First the others of this moment, then whatever else is due, on from here through the day.</summary>
        private void GoOn()
        {
            goOn.Stop();
            if (open == null) return;
            DuaSpot last = open;
            int round = daily.DoneOf(last.Moment, last.Entry);
            int place = last.Moment.Entries.IndexOf(last.Entry);
            DuaEntry next = last.Moment.Entries.Skip(place + 1).Concat(last.Moment.Entries.Take(place))
                .FirstOrDefault(entry => daily.DoneOf(last.Moment, entry) < Math.Min(round, entry.Times));
            if (next != null)
            {
                Choose(new DuaSpot(last.Moment, next), read: true);
                return;
            }
            foreach (DuaMomentCard card in cards.Where(card => card.Moment == last.Moment)) card.Open(false, true);
            DuaMoment[] order = clock.InOrder(daily.Moments).ToArray();
            int from = Array.IndexOf(order, last.Moment);
            Choose(daily.Due(clock)
                .Where(spot => spot.Moment != last.Moment)
                .OrderBy(spot => (Array.IndexOf(order, spot.Moment) - from + order.Length) % order.Length)
                .FirstOrDefault(), read: false);
        }

        /// <summary>Through all duas of the day in their order, without saying them.</summary>
        private void Step(int step)
        {
            DuaSpot[] all = cards.SelectMany(card => card.Moment.Entries.Select(entry => new DuaSpot(card.Moment, entry))).ToArray();
            int place = Array.FindIndex(all, spot => spot.Is(open));
            if (all.Length > 0) Choose(all[(place + step + all.Length) % all.Length], read: true);
        }

        private void ShowRest()
        {
            DuaMoment next = daily.Upcoming(clock);
            RestGo.Visibility = daily.Total == 0 || (!daily.Complete && next != null) ? Visibility.Visible : Visibility.Collapsed;
            if (daily.Total == 0)
            {
                SetRest("IconDaily", Texts.Say("Plani është bosh", "The plan is empty"), Texts.Say("Zgjidh duatë që do t'i thuash çdo ditë, dhe kur.", "Choose the duas you want to say every day, and when."));
                RestGo.Content = Texts.Say("Zgjidh duatë", "Choose duas");
            }
            else if (daily.Complete)
            {
                SetRest("IconStreak", Texts.Say("I the të gjitha sot", "You said all of them today"), $"MashaAllah! {(daily.Streak == 1 ? Texts.Say("Kjo është dita e parë.", "This is the first day.") : Texts.Say($"{daily.Streak} ditë radhazi.", $"{daily.Streak} days in a row."))}");
            }
            else
            {
                string text = next == null ? "" : $"{Texts.Say("Më pas", "Next")}: {next.Name}, {DuaClock.Text(clock.NextOf(next).Value)}";
                SetRest("IconDone", Texts.Say("Mbarove për tani", "Done for now"), text);
                RestGo.Content = Texts.Say("Vazhdo tani", "Go on now");
            }
        }

        private void SetRest(string icon, string title, string note)
        {
            RestIcon.Data = (Geometry)FindResource(icon);
            RestTitle.Text = title;
            RestText.Text = note;
        }

        private void LeaveRest()
        {
            if (daily.Total == 0)
            {
                Edited?.Invoke();
                return;
            }
            DuaMoment next = daily.Upcoming(clock);
            DuaEntry entry = next?.Entries.FirstOrDefault(item => !daily.IsDone(next, item));
            if (entry != null) Choose(new DuaSpot(next, entry), read: true);
        }

        private void Arrange(double width)
        {
            bool was = narrow;
            narrow = width < 820;
            Second.Width = narrow ? new GridLength(0) : new GridLength(7, GridUnitType.Star);
            Words.Margin = narrow ? new Thickness(20, 8, 20, 12) : new Thickness(30, 8, 30, 12);
            Week.Visibility = width < 900 ? Visibility.Collapsed : Visibility.Visible;
            EditText.Visibility = width < 620 ? Visibility.Collapsed : Visibility.Visible;
            if (was != narrow) ShowReading(false);
        }
    }
}
