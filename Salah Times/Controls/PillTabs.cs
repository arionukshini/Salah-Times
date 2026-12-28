using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace SalahTimes.Controls
{
    /// <summary>
    /// Row of pills: the blue one slides to the choice and a softer one glides under the mouse.
    /// Used for the top menu and for the minutes in the settings.
    /// </summary>
    public sealed class PillTabs : Border
    {
        private static int groups;

        private readonly StackPanel row = new StackPanel { Orientation = Orientation.Horizontal };
        private readonly Border chosen = new Border { Background = Palette.Accent.Brush() };
        private readonly Border hover = new Border { Background = Palette.Accent.Alpha(0.16).Brush(), Opacity = 0 };
        private readonly List<Item> items = new List<Item>();
        private readonly string group = "pills" + groups++;
        private int selected = -1;
        private bool compact;
        private double padding = 16;

        public PillTabs()
        {
            Background = Palette.Panel.Alpha(0.8).Brush();
            BorderBrush = Palette.Line.Brush();
            BorderThickness = new Thickness(1);
            Padding = new Thickness(4);
            HorizontalAlignment = HorizontalAlignment.Left;
            var back = new Canvas();
            back.Children.Add(hover);
            back.Children.Add(chosen);
            var layers = new Grid();
            layers.Children.Add(back);
            layers.Children.Add(row);
            Child = layers;
            row.MouseLeave += (sender, args) => hover.Animate(OpacityProperty, 0, Motion.Quick);
            row.SizeChanged += (sender, args) => PlaceChosen();
        }

        public event Action<int> Selected;

        public double PillHeight { get; set; } = 40;

        public double PillPadding
        {
            get => padding;
            set
            {
                if (padding == value) return;
                padding = value;
                foreach (Item item in items) item.Button.Padding = new Thickness(value, 0, value, 0);
            }
        }

        /// <summary>Only the chosen pill keeps its label, for small windows.</summary>
        public bool Compact
        {
            set
            {
                if (compact == value) return;
                compact = value;
                ShowLabels();
            }
        }

        public void Add(string label, Geometry icon = null, string name = null)
        {
            var text = new TextBlock { Text = label, VerticalAlignment = VerticalAlignment.Center };
            var content = new StackPanel { Orientation = Orientation.Horizontal };
            if (icon != null)
            {
                text.Margin = new Thickness(9, 0, 0, 0);
                content.Children.Add(new Icon { Data = icon, Size = 19, VerticalAlignment = VerticalAlignment.Center });
            }
            content.Children.Add(text);

            int index = items.Count;
            var brush = new SolidColorBrush(Palette.Muted);
            var button = new RadioButton
            {
                Style = (Style)Application.Current.FindResource("BareRadio"),
                GroupName = group,
                Content = content,
                Foreground = brush,
                Height = PillHeight,
                MinWidth = PillHeight + 2,
                Padding = new Thickness(PillPadding, 0, PillPadding, 0)
            };
            AutomationProperties.SetName(button, name ?? label);
            button.Checked += (sender, args) => Choose(index);
            button.MouseEnter += (sender, args) => Hover(index);
            button.MouseLeave += (sender, args) => brush.Animate(index == selected ? Colors.White : Palette.Muted);
            items.Add(new Item { Button = button, Text = text, Brush = brush, HasIcon = icon != null });
            row.Children.Add(button);

            CornerRadius = new CornerRadius(PillHeight / 2 + 5);
            chosen.CornerRadius = hover.CornerRadius = new CornerRadius(PillHeight / 2);
            chosen.Height = hover.Height = PillHeight;
        }

        /// <summary>The same pills with other words on them.</summary>
        public void Rename(params string[] labels)
        {
            for (int i = 0; i < labels.Length; i++)
            {
                items[i].Text.Text = labels[i];
                AutomationProperties.SetName(items[i].Button, labels[i]);
            }
            PlaceChosen();
        }

        public void Select(int index) => items[index].Button.IsChecked = true;

        private void Choose(int index)
        {
            if (index == selected) return;
            if (selected >= 0) items[selected].Brush.Animate(Palette.Muted);
            selected = index;
            items[index].Brush.Animate(Colors.White);
            hover.Animate(OpacityProperty, 0, Motion.Quick);
            ShowLabels();
            PlaceChosen();
            Selected?.Invoke(index);
        }

        private void ShowLabels()
        {
            for (int i = 0; i < items.Count; i++)
            {
                bool show = !compact || !items[i].HasIcon || i == selected;
                items[i].Text.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
            }
        }

        private void Hover(int index)
        {
            if (index == selected) return;
            items[index].Brush.Animate(Palette.Ink);
            // Appears in place, then glides from pill to pill.
            Place(hover, index, hover.Opacity < 0.05 ? 0 : Motion.Normal);
            hover.Animate(OpacityProperty, 1, Motion.Quick);
        }

        private void PlaceChosen()
        {
            if (selected >= 0) Place(chosen, selected, chosen.ActualWidth > 0 ? Motion.Normal : 0);
        }

        private void Place(FrameworkElement pill, int index, int ms)
        {
            RadioButton button = items[index].Button;
            row.UpdateLayout();
            if (button.ActualWidth <= 0) return;
            double left = button.TranslatePoint(new Point(), row).X;
            bool placed = !double.IsNaN(pill.Width);
            pill.Animate(Canvas.LeftProperty, left, ms, placed ? (double?)null : left);
            pill.Animate(WidthProperty, button.ActualWidth, ms, placed ? (double?)null : button.ActualWidth);
        }

        private sealed class Item
        {
            public RadioButton Button;
            public TextBlock Text;
            public SolidColorBrush Brush;
            public bool HasIcon;
        }
    }
}
