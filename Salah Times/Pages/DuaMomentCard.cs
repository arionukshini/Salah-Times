using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    /// <summary>One moment of the day in the daily rundown. It opens to show its duas.</summary>
    internal sealed class DuaMomentCard : Border
    {
        private readonly DailyDuas daily;
        private readonly Reveal reveal = new Reveal();
        private readonly List<Row> rows = new List<Row>();
        private readonly SolidColorBrush line = new SolidColorBrush(Palette.Line);
        private readonly RotateTransform turn = new RotateTransform();
        private readonly TextBlock time = new TextBlock { FontSize = 14, Foreground = Palette.Faint.Brush(), TextTrimming = TextTrimming.CharacterEllipsis };
        private readonly TextBlock count = new TextBlock { FontSize = 14, FontWeight = FontWeights.Medium, Foreground = Palette.Muted.Brush(), VerticalAlignment = VerticalAlignment.Center };
        private readonly Icon finished = new Icon { Size = 20, Thickness = 2.4, Foreground = Palette.Sky.Brush(), VerticalAlignment = VerticalAlignment.Center };
        private readonly Border nowMark = new Border { CornerRadius = new CornerRadius(10), Background = Palette.Accent.Brush(), Padding = new Thickness(8, 1, 8, 2), Margin = new Thickness(9, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        private readonly Icon bell = new Icon { Data = Find("IconBell"), Size = 13, Foreground = Palette.Faint.Brush(), Margin = new Thickness(7, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        private bool isOpen;

        public DuaMomentCard(DuaMoment moment, DailyDuas daily)
        {
            Moment = moment;
            this.daily = daily;
            Background = Palette.Panel.Brush();
            BorderBrush = line;
            BorderThickness = new Thickness(1);
            CornerRadius = new CornerRadius(24);
            Padding = new Thickness(6);
            Margin = new Thickness(0, 0, 0, 10);

            var list = new StackPanel { Margin = new Thickness(0, 2, 0, 2) };
            foreach (DuaEntry entry in moment.Entries)
            {
                var row = new Row(new DuaSpot(moment, entry), daily);
                row.Chosen += spot => Chosen?.Invoke(spot);
                rows.Add(row);
                list.Children.Add(row);
            }
            reveal.Child = list;
            Child = new StackPanel { Children = { MakeHead(), reveal } };
        }

        /// <summary>One of its duas was clicked.</summary>
        public event Action<DuaSpot> Chosen;

        public DuaMoment Moment { get; }

        public void Open(bool value, bool animate)
        {
            isOpen = value;
            reveal.Show(value, animate);
            turn.Animate(RotateTransform.AngleProperty, value ? 180 : 0, animate ? Motion.Normal : 0);
        }

        public void Show(DuaClock clock, bool isNow, DuaSpot open)
        {
            time.Text = clock.TextOf(Moment);
            bell.Visibility = Moment.Remind ? Visibility.Visible : Visibility.Collapsed;
            nowMark.Visibility = isNow ? Visibility.Visible : Visibility.Collapsed;
            line.Animate(isNow ? Palette.Accent.Alpha(0.6) : Palette.Line, Motion.Normal);
            int all = 0;
            foreach (DuaEntry entry in Moment.Entries) all += entry.Times;
            int done = daily.DoneIn(Moment);
            count.Text = $"{done}/{all}";
            count.Visibility = done >= all ? Visibility.Collapsed : Visibility.Visible;
            finished.Visibility = done >= all ? Visibility.Visible : Visibility.Collapsed;
            foreach (Row row in rows) row.Show(open);
        }

        private Button MakeHead()
        {
            var icon = new Icon { Data = Find(Moment.Icon), Size = 20, Foreground = Palette.Sky.Brush(), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var tile = new Border { Width = 42, Height = 42, CornerRadius = new CornerRadius(14), Background = Palette.Accent.Alpha(0.15).Brush(), Child = icon };
            finished.Data = Find("IconCheck");
            nowMark.Child = new TextBlock { Text = Texts.Say("Tani", "Now"), FontSize = 12, FontWeight = FontWeights.Medium, Foreground = Brushes.White };
            var arrow = new Icon { Data = Find("IconChevronDown"), Size = 18, Foreground = Palette.Faint.Brush(), Margin = new Thickness(10, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = turn };

            var name = new TextBlock { Text = Moment.Name, FontSize = 16, FontWeight = FontWeights.Medium, TextTrimming = TextTrimming.CharacterEllipsis };
            DockPanel.SetDock(nowMark, Dock.Right);
            var top = new DockPanel { HorizontalAlignment = HorizontalAlignment.Left, Children = { nowMark, name } };
            var texts = new StackPanel { Margin = new Thickness(13, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center, Children = { top, new StackPanel { Orientation = Orientation.Horizontal, Children = { time, bell } } } };

            var right = new StackPanel { Orientation = Orientation.Horizontal, Children = { count, finished, arrow } };
            Typography.SetNumeralAlignment(count, FontNumeralAlignment.Tabular);
            DockPanel.SetDock(right, Dock.Right);
            var head = new Button
            {
                Style = (Style)Application.Current.FindResource("DuaRow"),
                Padding = new Thickness(8, 7, 8, 7),
                Content = new DockPanel { Children = { tile, right, texts } }
            };
            AutomationProperties.SetName(head, Moment.Name);
            head.Click += (sender, args) => Open(!isOpen, true);
            return head;
        }

        private static Geometry Find(string icon) => (Geometry)Application.Current.FindResource(icon);

        /// <summary>One dua. The circle marks it as said, or takes that back; the rest opens it to read.</summary>
        private sealed class Row : Button
        {
            private readonly DuaSpot spot;
            private readonly DailyDuas daily;
            private readonly Ring ring = new Ring { Thickness = 2.5, Foreground = Palette.Sky.Brush() };
            private readonly Grid full = new Grid { Opacity = 0 };
            private readonly Button mark;
            private readonly TextBlock name = new TextBlock { FontWeight = FontWeights.Medium, TextTrimming = TextTrimming.CharacterEllipsis, VerticalAlignment = VerticalAlignment.Center };
            private readonly TextBlock times = new TextBlock { FontSize = 14, Foreground = Palette.Faint.Brush(), Margin = new Thickness(10, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };

            public Row(DuaSpot spot, DailyDuas daily)
            {
                this.spot = spot;
                this.daily = daily;
                Style = (Style)Application.Current.FindResource("DuaRow");
                Padding = new Thickness(9, 7, 8, 7);
                full.Children.Add(new Ellipse { Fill = Palette.Accent.Brush() });
                full.Children.Add(new Icon { Data = Find("IconCheck"), Size = 15, Thickness = 3, Foreground = Brushes.White, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center });
                mark = new Button
                {
                    Style = (Style)Application.Current.FindResource("BareButton"),
                    Padding = new Thickness(6),
                    Width = 38,
                    Height = 38,
                    Content = new Grid { Children = { ring, full } }
                };
                mark.Click += (sender, args) =>
                {
                    args.Handled = true;
                    daily.Say(spot.Moment, spot.Entry, daily.IsDone(spot.Moment, spot.Entry) ? -1 : 1);
                };
                Typography.SetNumeralAlignment(times, FontNumeralAlignment.Tabular);
                name.Text = spot.Entry.Dua.Name;
                name.Margin = new Thickness(9, 0, 0, 0);
                DockPanel.SetDock(times, Dock.Right);
                Content = new DockPanel { Children = { mark, times, name } };
                Click += (sender, args) => Chosen?.Invoke(spot);
            }

            public event Action<DuaSpot> Chosen;

            public void Show(DuaSpot open)
            {
                int done = daily.DoneOf(spot.Moment, spot.Entry), of = spot.Entry.Times, count = spot.Entry.Dua.Count;
                bool isDone = done >= of;
                Tag = spot.Is(open) ? "Chosen" : null;
                ring.Animate(Ring.ShareProperty, (double)done / of);
                full.Animate(OpacityProperty, isDone ? 1 : 0, Motion.Quick);
                name.Foreground = (isDone ? Palette.Faint : Palette.Ink).Brush();
                times.Text = of > 1 ? $"{done}/{of}" : count > 1 ? count + "×" : "";
                AutomationProperties.SetName(this, name.Text);
                AutomationProperties.SetName(mark, $"{(isDone ? Texts.Say("Zhbëje", "Undo") : Texts.Say("E thashë", "I said it"))}: {name.Text}");
            }
        }
    }
}
