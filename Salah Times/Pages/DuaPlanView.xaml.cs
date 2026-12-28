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
    /// Here the user makes the day their own: which moments it has, when they are, and what is said in them.
    /// Every change is saved right away.
    /// </summary>
    public partial class DuaPlanView : UserControl
    {
        private readonly DailyDuas daily = DailyDuas.Current;
        private DuaClock clock;
        private IReadOnlyList<DuaMoment> filled; // the plan the cards were made from
        private int fills;

        public DuaPlanView()
        {
            InitializeComponent();
            BackButton.Click += (sender, args) => Closed?.Invoke();
            PickerBack.Click += (sender, args) => Back();
            Reset.Click += (sender, args) => AskToReset();
            Reset.LostKeyboardFocus += (sender, args) => ShowReset(false);
            AddMoment.Click += (sender, args) =>
            {
                DuaMomentEditor card = MakeCard(daily.AddMoment(clock.Now / 5 * 5));
                Cards.Children.Add(card);
                ShowMoves();
                card.Enter();
                card.FocusName();
            };
            IsVisibleChanged += (sender, args) =>
            {
                daily.Editing = IsVisible;
                // Another device brought a new plan while another tab was open.
                if (IsVisible && filled != null && filled != daily.Moments) Open();
            };
            SizeChanged += (sender, args) =>
            {
                Cards.Columns = args.NewSize.Width < 940 ? 1 : 2;
                ((FrameworkElement)Cards.Parent).MaxWidth = args.NewSize.Width < 940 ? Sizes.ReadingWidth : Sizes.PageWidth;
            };
        }

        /// <summary>Back to the daily rundown.</summary>
        public event Action Closed;

        /// <summary>Called each time it is opened. The moments keep their places until then, also when their times change.</summary>
        internal void Open()
        {
            Plan.Visibility = Visibility.Visible;
            Picker.Visibility = Visibility.Collapsed;
            ShowReset(false);
            Fill();
            Scroll.ScrollToTop();
        }

        internal void Follow(DuaClock now)
        {
            clock = now;
            if (!IsVisible) return;
            foreach (DuaMomentEditor card in Editors) card.Follow(clock);
        }

        /// <summary>From the list of all duas to the plan. False when the plan is what is open.</summary>
        internal bool Back()
        {
            if (Picker.Visibility != Visibility.Visible) return false;
            fills++;
            Picker.Visibility = Visibility.Collapsed;
            Plan.Visibility = Visibility.Visible;
            Plan.Enter(-14, 0, ms: Motion.Normal);
            foreach (DuaMomentEditor card in Editors) card.Fill();
            ShowMoves();
            return true;
        }

        private IEnumerable<DuaMomentEditor> Editors => Cards.Children.Cast<DuaMomentEditor>();

        private void Fill()
        {
            filled = daily.Moments;
            Cards.Children.Clear();
            foreach (DuaMoment moment in clock.InOrder(daily.Moments)) Cards.Children.Add(MakeCard(moment));
            ShowMoves();
        }

        private DuaMomentEditor MakeCard(DuaMoment moment)
        {
            var card = new DuaMomentEditor(moment, daily);
            card.Follow(clock);
            card.Picking += () => Pick(moment);
            card.Moving += (entry, step) => Move(card, entry, step);
            card.Refilled += ShowMoves;
            card.Removed += () =>
            {
                daily.RemoveMoment(moment);
                Cards.Children.Remove(card);
                ShowMoves();
            };
            return card;
        }

        /// <summary>One place up or down. From the end of a moment it goes over to the next one.</summary>
        private void Move(DuaMomentEditor card, DuaEntry entry, int step)
        {
            int place = card.Moment.Entries.IndexOf(entry) + step;
            DuaMomentEditor target = card;
            if (place < 0 || place >= card.Moment.Entries.Count)
            {
                target = Editors.ElementAtOrDefault(Cards.Children.IndexOf(card) + step);
                if (target == null) return;
                place = step > 0 ? 0 : target.Moment.Entries.Count;
            }
            daily.Move(entry, card.Moment, target.Moment, place);
            card.Fill();
            if (target != card) target.Fill();
            ShowMoves();
            target.FocusMove(entry, step);
        }

        /// <summary>The very first dua cannot go up, and the last one cannot go down.</summary>
        private void ShowMoves()
        {
            DuaMomentEditor[] all = Editors.ToArray();
            for (int i = 0; i < all.Length; i++) all[i].ShowMoves(i > 0, i < all.Length - 1);
        }

        /// <summary>The first click asks, the second one does it.</summary>
        private void AskToReset()
        {
            if (Reset.Tag == null)
            {
                ShowReset(true);
                return;
            }
            daily.Reset();
            ShowReset(false);
            Fill();
            Cards.Enter();
        }

        private void ShowReset(bool asked)
        {
            Reset.Tag = asked ? "Asked" : null;
            Reset.Content = asked ? Texts.Say("Po, ktheje planin", "Yes, bring it back") : Texts.Say("Plani fillestar", "Default plan");
            Reset.ToolTip = Texts.Say("Kthen momentet dhe duatë me të cilat vjen aplikacioni", "Brings back the moments and duas the app comes with");
        }

        /// <summary>All duas under their categories, to put into a moment or take out of it.</summary>
        private async void Pick(DuaMoment moment)
        {
            int turn = ++fills;
            Plan.Visibility = Visibility.Collapsed;
            Picker.Visibility = Visibility.Visible;
            Picker.Enter(14, 0, ms: Motion.Normal);
            PickerTitle.Text = moment.Name;
            PickerScroll.ScrollToTop();
            Choices.Children.Clear();
            foreach (DuaCategory category in Duas.Categories)
            {
                Choices.Children.Add(new TextBlock { Text = category.Name, FontSize = 20, FontWeight = FontWeights.SemiBold, Margin = new Thickness(4, Choices.Children.Count == 0 ? 0 : 24, 4, 10) });
                var grid = new TileGrid { MinTile = 320, Gap = 8 };
                Choices.Children.Add(grid);
                foreach (Dua dua in category.Duas) grid.Children.Add(new Choice(dua, moment, daily));
                await Dispatcher.Yield(DispatcherPriority.Background);
                if (turn != fills) return;
            }
        }

        private sealed class Choice : Button
        {
            private readonly Dua dua;
            private readonly DuaMoment moment;
            private readonly DailyDuas daily;
            private readonly Icon icon = new Icon { Size = 18, Thickness = 2.4, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(4, 0, 14, 0) };
            private readonly TextBlock note = new TextBlock { FontSize = 14, Foreground = Palette.Faint.Brush(), TextTrimming = TextTrimming.CharacterEllipsis };

            public Choice(Dua dua, DuaMoment moment, DailyDuas daily)
            {
                this.dua = dua;
                this.moment = moment;
                this.daily = daily;
                Style = (Style)Application.Current.FindResource("DuaRow");
                Padding = new Thickness(12, 9, 12, 9);
                var texts = new StackPanel
                {
                    Children = { new TextBlock { Text = dua.Name, FontSize = 16, FontWeight = FontWeights.Medium, TextTrimming = TextTrimming.CharacterEllipsis }, note }
                };
                Content = new DockPanel { Children = { icon, texts } };
                Show();
            }

            protected override void OnClick()
            {
                base.OnClick();
                if (moment.Entries.RemoveAll(entry => entry.Dua == dua) == 0) moment.Entries.Add(new DuaEntry(dua, moment.UsualTimes));
                daily.Keep();
                Show();
            }

            private void Show()
            {
                bool here = moment.Entries.Any(entry => entry.Dua == dua);
                DuaMoment other = here ? null : daily.MomentOf(dua);
                Tag = here ? "Chosen" : null;
                icon.Data = (Geometry)Application.Current.FindResource(here ? "IconCheck" : "IconPlus");
                icon.Foreground = (here ? Palette.Sky : Palette.Faint).Brush();
                note.Text = other == null ? dua.Source : $"{dua.Source}  ·  {other.Name}";
                AutomationProperties.SetName(this, dua.Name);
                AutomationProperties.SetItemStatus(this, here ? Texts.Say("Zgjedhur", "Chosen") : "");
            }
        }
    }
}
