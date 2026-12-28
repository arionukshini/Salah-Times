using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    /// <summary>One moment in the plan: its name, its time, and its duas in their order.</summary>
    internal sealed class DuaMomentEditor : Border
    {
        private const int Step = 5; // minutes

        private readonly DailyDuas daily;
        private readonly TextBox name = MakeBox(18, FontWeights.SemiBold);
        private readonly TextBlock result = new TextBlock { Foreground = Palette.Muted.Brush(), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 0, 0) };
        private readonly TextBox time = MakeBox(17, FontWeights.SemiBold);
        private readonly TextBlock distance = new TextBlock { FontWeight = FontWeights.Medium, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center, MinWidth = 104 };
        private readonly PillTabs prayers = new PillTabs { PillHeight = 32, PillPadding = 10, Margin = new Thickness(0, 10, 0, 0) };
        private readonly StackPanel list = new StackPanel { Margin = new Thickness(0, 12, 0, 6) };
        private readonly List<Row> rows = new List<Row>();
        private readonly Button remove;
        private DuaClock clock;

        public DuaMomentEditor(DuaMoment moment, DailyDuas daily)
        {
            Moment = moment;
            this.daily = daily;
            Background = Palette.Panel.Brush();
            BorderBrush = Palette.Line.Brush();
            BorderThickness = new Thickness(1);
            CornerRadius = new CornerRadius(28);
            Padding = new Thickness(20, 18, 20, 16);

            remove = MakeTool("IconTrash", Texts.Say("Hiqe momentin", "Remove the moment"));
            remove.Click += (sender, args) => AskToRemove();
            remove.LostKeyboardFocus += (sender, args) => ShowRemove(false);
            Child = new StackPanel { Children = { MakeTop(), MakeTime(), prayers, list, MakeAdd() } };
            Fill();
        }

        /// <summary>The user wants to choose the duas from the whole list.</summary>
        public event Action Picking;

        /// <summary>A dua goes one place up (-1) or down (1).</summary>
        public event Action<DuaEntry, int> Moving;

        public event Action Removed;

        /// <summary>Its rows were made anew.</summary>
        public event Action Refilled;

        public DuaMoment Moment { get; }

        public void Follow(DuaClock now)
        {
            clock = now;
            ShowTime();
        }

        public void Fill()
        {
            list.Children.Clear();
            rows.Clear();
            foreach (DuaEntry entry in Moment.Entries)
            {
                var row = new Row(entry);
                row.Changed += daily.Keep;
                row.Moving += step => Moving?.Invoke(entry, step);
                row.Removed += () =>
                {
                    Moment.Entries.Remove(entry);
                    daily.Keep();
                    Refill();
                };
                rows.Add(row);
                list.Children.Add(row);
            }
            if (rows.Count == 0) list.Children.Add(new TextBlock { Text = Texts.Say("Këtu ende nuk ka dua.", "There are no duas here yet."), FontSize = 14, Foreground = Palette.Faint.Brush(), Margin = new Thickness(2, 6, 0, 6) });
        }

        public void ShowMoves(bool isAnyBefore, bool isAnyAfter)
        {
            for (int i = 0; i < rows.Count; i++) rows[i].ShowMoves(isAnyBefore || i > 0, isAnyAfter || i < rows.Count - 1);
        }

        /// <summary>A new moment wants a name first.</summary>
        public void FocusName() => Dispatcher.BeginInvoke(new Action(() =>
        {
            BringIntoView();
            name.Focus();
        }), DispatcherPriority.Loaded);

        /// <summary>The row was made anew, and the keyboard goes on from the same button.</summary>
        public void FocusMove(DuaEntry entry, int step) => rows.FirstOrDefault(row => row.Entry == entry)?.FocusMove(step);

        private void Refill()
        {
            Fill();
            Refilled?.Invoke();
        }

        private UIElement MakeTop()
        {
            var tile = new Border
            {
                Width = 42,
                Height = 42,
                CornerRadius = new CornerRadius(14),
                Background = Palette.Accent.Alpha(0.15).Brush(),
                Child = new Icon { Data = Find(Moment.Icon), Size = 20, Foreground = Palette.Sky.Brush(), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
            };
            name.Text = Moment.Name;
            name.MaxLength = 40;
            name.Margin = new Thickness(10, 0, 10, 0);
            AutomationProperties.SetName(name, Texts.Say("Emri i momentit", "Name of the moment"));
            WhenLeft(name, () =>
            {
                if (name.Text == Moment.Name) return;
                Moment.Name = name.Text;
                name.Text = Moment.Name; // an empty one gets its first name back
                daily.Keep();
            });
            var bell = new ToggleButton { Style = (Style)Application.Current.FindResource("VerseTool"), Content = Find("IconBell"), IsChecked = Moment.Remind, VerticalAlignment = VerticalAlignment.Center };
            string help = Texts.Say("Njoftim në Windows kur vjen koha", "A Windows notification when it is time");
            bell.ToolTip = help;
            AutomationProperties.SetName(bell, $"{help}: {Moment.Name}");
            bell.Checked += (sender, args) => SetBell(true);
            bell.Unchecked += (sender, args) => SetBell(false);
            DockPanel.SetDock(remove, Dock.Right);
            DockPanel.SetDock(bell, Dock.Right);
            return new DockPanel { Children = { tile, remove, bell, name } };

            void SetBell(bool on)
            {
                Moment.Remind = on;
                daily.Keep();
            }
        }

        private UIElement MakeTime()
        {
            var kinds = new PillTabs { PillHeight = 34, PillPadding = 13, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
            kinds.Add(Texts.Say("Ora", "Clock"));
            kinds.Add(Texts.Say("Namazi", "Prayer"));
            kinds.Add(Texts.Say("Çdo namaz", "Every prayer"));
            kinds.Select((int)Moment.Time);
            kinds.Selected += index => ChangeKind((DuaTime)index);
            AutomationProperties.SetName(kinds, Texts.Say("Koha sipas", "Time by"));

            foreach (PrayerId prayer in Enum.GetValues(typeof(PrayerId))) prayers.Add(PrayerTimes.NameOf(prayer));
            prayers.Select((int)Moment.Prayer);
            prayers.Selected += index =>
            {
                Moment.Prayer = (PrayerId)index;
                TimeChanged();
            };

            Button less = MakeTool("IconMinus", Texts.Say("Më herët", "Earlier"));
            Button more = MakeTool("IconPlus", Texts.Say("Më vonë", "Later"));
            less.Click += (sender, args) => Shift(-Step);
            more.Click += (sender, args) => Shift(Step);
            time.Width = 72;
            time.TextAlignment = TextAlignment.Center;
            AutomationProperties.SetName(time, Texts.Say("Ora e momentit", "Time of the moment"));
            WhenLeft(time, ReadTime);

            var stepper = new Border
            {
                CornerRadius = new CornerRadius(21),
                Height = 42,
                Padding = new Thickness(2),
                Background = Palette.Night.Alpha(0.4).Brush(),
                BorderBrush = Palette.Line.Brush(),
                BorderThickness = new Thickness(1),
                Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { less, time, distance, more } }
            };
            var line = new WrapPanel { Margin = new Thickness(0, 14, 0, 0) };
            line.Children.Add(kinds);
            line.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 5, 0, 5), Children = { stepper, result } });
            return line;
        }

        private UIElement MakeAdd()
        {
            var add = new Button
            {
                Style = (Style)Application.Current.FindResource("TextButton"),
                HorizontalAlignment = HorizontalAlignment.Left,
                Padding = new Thickness(6, 8, 12, 8),
                Content = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Children =
                    {
                        new Icon { Data = Find("IconPlus"), Size = 17, VerticalAlignment = VerticalAlignment.Center },
                        new TextBlock { Text = Texts.Say("Zgjidh duatë", "Choose duas"), FontWeight = FontWeights.Medium, Margin = new Thickness(9, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }
                    }
                }
            };
            AutomationProperties.SetName(add, $"{Texts.Say("Zgjidh duatë", "Choose duas")}: {Moment.Name}");
            add.Click += (sender, args) => Picking?.Invoke();
            return add;
        }

        private void ChangeKind(DuaTime kind)
        {
            // From a prayer to the clock it stays at the same time.
            int minutes = kind == DuaTime.Clock ? clock.TimeOf(Moment) / Step * Step : kind == DuaTime.EveryPrayer ? 10 : 0;
            Moment.Time = kind;
            Moment.Minutes = minutes;
            // What belongs to every prayer is said five times, and everything else once.
            foreach (DuaEntry entry in Moment.Entries.Where(entry => entry.Times == 1 || entry.Times == 5)) entry.Times = Moment.UsualTimes;
            Refill();
            TimeChanged();
        }

        private void Shift(int minutes)
        {
            Moment.Minutes += minutes;
            TimeChanged();
        }

        private void TimeChanged()
        {
            ShowTime();
            daily.Keep();
        }

        private void ShowTime()
        {
            bool isClock = Moment.Time == DuaTime.Clock;
            time.Visibility = isClock ? Visibility.Visible : Visibility.Collapsed;
            distance.Visibility = isClock ? Visibility.Collapsed : Visibility.Visible;
            prayers.Visibility = Moment.Time == DuaTime.Prayer ? Visibility.Visible : Visibility.Collapsed;
            time.Text = DuaClock.Text(Moment.Time == DuaTime.Clock ? Moment.Minutes : 0);
            int minutes = Moment.Minutes;
            distance.Text = minutes == 0 ? Texts.Say("në kohë", "on time") : $"{Math.Abs(minutes)} min {(minutes < 0 ? Texts.Say("para", "before") : Texts.Say("pas", "after"))}";
            result.Text = Moment.Time == DuaTime.Prayer ? DuaClock.Text(clock.TimeOf(Moment)) : "";
        }

        /// <summary>"7:30", "0730", "7.30" and "7" are all fine. Anything else goes back to what it was.</summary>
        private void ReadTime()
        {
            Match parts = Regex.Match(time.Text.Trim(), @"^(\d{1,2})(?:[:.\s]?(\d{2}))?$");
            if (parts.Success && Moment.Time == DuaTime.Clock)
            {
                int hours = int.Parse(parts.Groups[1].Value), minutes = parts.Groups[2].Success ? int.Parse(parts.Groups[2].Value) : 0;
                if (hours < 24 && minutes < 60 && hours * 60 + minutes != Moment.Minutes)
                {
                    Moment.Minutes = hours * 60 + minutes;
                    daily.Keep();
                }
            }
            ShowTime();
        }

        /// <summary>The first click asks, unless there is nothing in it.</summary>
        private void AskToRemove()
        {
            if (remove.Tag == null && Moment.Entries.Count > 0) ShowRemove(true);
            else Removed?.Invoke();
        }

        private void ShowRemove(bool asked)
        {
            remove.Tag = asked ? "Asked" : null;
            AutomationProperties.SetName(remove, asked ? Texts.Say("Po, hiqe momentin", "Yes, remove the moment") : Texts.Say("Hiqe momentin", "Remove the moment"));
            remove.Width = asked ? double.NaN : 36;
            remove.Padding = asked ? new Thickness(14, 0, 14, 0) : new Thickness(0);
            remove.Content = asked
                ? (object)new TextBlock { Text = Texts.Say("Po, hiqe", "Yes, remove"), FontSize = 14, FontWeight = FontWeights.Medium, Foreground = Palette.Sky.Brush() }
                : new Icon { Data = Find("IconTrash"), Size = 18 };
        }

        /// <summary>A text field without a frame, which gets a line below it while it is used.</summary>
        private static TextBox MakeBox(double size, FontWeight weight)
        {
            var box = new TextBox
            {
                FontSize = size,
                FontWeight = weight,
                Background = Brushes.Transparent,
                Foreground = Palette.Ink.Brush(),
                CaretBrush = Palette.Sky.Brush(),
                SelectionBrush = Palette.Accent.Brush(),
                BorderBrush = Brushes.Transparent,
                BorderThickness = new Thickness(0, 0, 0, 1.5),
                Padding = new Thickness(1, 3, 1, 3),
                VerticalAlignment = VerticalAlignment.Center,
                FocusVisualStyle = null,
                Style = (Style)Application.Current.FindResource("DuaBox")
            };
            return box;
        }

        /// <summary>When the user is done with a field, with the keyboard or by clicking elsewhere.</summary>
        private static void WhenLeft(TextBox box, Action done)
        {
            box.GotKeyboardFocus += (sender, args) => box.Dispatcher.BeginInvoke(new Action(box.SelectAll));
            box.LostKeyboardFocus += (sender, args) => done();
            box.KeyDown += (sender, args) =>
            {
                if (args.Key != Key.Enter) return;
                done();
                box.SelectAll();
                args.Handled = true;
            };
        }

        private static Button MakeTool(string icon, string name)
        {
            var button = new Button { Style = (Style)Application.Current.FindResource("DuaTool"), Content = new Icon { Data = Find(icon), Size = 18 }, VerticalAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(button, name);
            return button;
        }

        private static Geometry Find(string icon) => (Geometry)Application.Current.FindResource(icon);

        /// <summary>One dua: how many times a day, and its place.</summary>
        private sealed class Row : Border
        {
            private readonly TextBlock times = new TextBlock { FontSize = 14, FontWeight = FontWeights.Medium, Foreground = Palette.Muted.Brush(), TextAlignment = TextAlignment.Center, MinWidth = 26, VerticalAlignment = VerticalAlignment.Center };
            private readonly Button less = MakeTool("IconMinus", Texts.Say("Më rrallë në ditë", "Fewer times a day"));
            private readonly Button more = MakeTool("IconPlus", Texts.Say("Më shpesh në ditë", "More times a day"));
            private readonly Button up = MakeTool("IconArrowUp", Texts.Say("Lëvize lart", "Move up"));
            private readonly Button down = MakeTool("IconArrowDown", Texts.Say("Lëvize poshtë", "Move down"));

            public Row(DuaEntry entry)
            {
                Entry = entry;
                Button remove = MakeTool("IconClose", Texts.Say("Hiqe", "Remove"));
                less.Click += (sender, args) => Change(-1);
                more.Click += (sender, args) => Change(1);
                up.Click += (sender, args) => Moving?.Invoke(-1);
                down.Click += (sender, args) => Moving?.Invoke(1);
                remove.Click += (sender, args) => Removed?.Invoke();
                Typography.SetNumeralAlignment(times, FontNumeralAlignment.Tabular);
                foreach (Button button in new[] { less, more, up, down, remove }) button.Width = button.Height = 32;
                up.Margin = new Thickness(8, 0, 0, 0);

                var tools = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Children = { less, times, more, up, down, remove } };
                DockPanel.SetDock(tools, Dock.Right);
                Child = new DockPanel
                {
                    Children = { tools, new TextBlock { Text = entry.Dua.Name, ToolTip = entry.Dua.Name, FontWeight = FontWeights.Medium, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center } }
                };
                Padding = new Thickness(2, 5, 0, 5);
                BorderBrush = Palette.Line.Brush();
                BorderThickness = new Thickness(0, 1, 0, 0);
                AutomationProperties.SetName(this, entry.Dua.Name);
                ShowTimes();
            }

            public event Action Changed;
            public event Action<int> Moving;
            public event Action Removed;

            public DuaEntry Entry { get; }

            public void ShowMoves(bool isUp, bool isDown)
            {
                up.IsEnabled = isUp;
                down.IsEnabled = isDown;
            }

            public void FocusMove(int step) => (step < 0 ? up : down).Focus();

            private void Change(int step)
            {
                Entry.Times += step;
                ShowTimes();
                Changed?.Invoke();
            }

            private void ShowTimes()
            {
                times.Text = Entry.Times + "×";
                string help = Entry.Times == 1 ? Texts.Say("Një herë në ditë", "Once a day") : Texts.Say($"{Entry.Times} herë në ditë", $"{Entry.Times} times a day");
                times.ToolTip = help;
                AutomationProperties.SetName(times, help);
                less.IsEnabled = Entry.Times > 1;
                more.IsEnabled = Entry.Times < DuaEntry.MostTimes;
            }
        }
    }
}
