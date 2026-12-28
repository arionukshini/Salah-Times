using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using SalahTimes.Core;

namespace SalahTimes.Controls
{
    /// <summary>Hours, minutes and seconds. Each digit rolls in when it changes.</summary>
    public sealed class Countdown : StackPanel
    {
        private const double LineHeight = 1.04;
        private readonly Digit[] digits = new Digit[6];
        private readonly TextBlock[] colons = new TextBlock[2];

        public Countdown()
        {
            Orientation = Orientation.Horizontal;
            string[] units = { Texts.Say("orë", "hrs"), "min", Texts.Say("sek", "sec") };
            for (int part = 0; part < 3; part++)
            {
                if (part > 0)
                {
                    Children.Add(colons[part - 1] = new TextBlock
                    {
                        Text = ":",
                        Foreground = Palette.Accent.Alpha(0.75).Brush(),
                        FontWeight = FontWeights.SemiBold,
                        LineStackingStrategy = LineStackingStrategy.BlockLineHeight
                    });
                }
                var pair = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
                pair.Children.Add(digits[part * 2] = new Digit());
                pair.Children.Add(digits[part * 2 + 1] = new Digit());
                var column = new StackPanel();
                column.Children.Add(pair);
                column.Children.Add(new TextBlock
                {
                    Text = units[part],
                    FontSize = 13,
                    Foreground = Palette.Faint.Brush(),
                    HorizontalAlignment = HorizontalAlignment.Center
                });
                Children.Add(column);
            }
        }

        public void Set(TimeSpan left)
        {
            int total = Math.Max(0, (int)Math.Ceiling(left.TotalSeconds));
            string text = $"{total / 3600:00}{total / 60 % 60:00}{total % 60:00}";
            // Behind another window nobody sees them roll, and it would cost the battery all day.
            bool roll = Window.GetWindow(this)?.IsActive == true;
            for (int i = 0; i < digits.Length; i++) digits[i].Set(text[i], roll);
        }

        public void SetSize(double size)
        {
            foreach (Digit digit in digits) digit.SetSize(size);
            foreach (TextBlock colon in colons)
            {
                colon.FontSize = size * 0.88;
                colon.LineHeight = size * LineHeight;
                colon.Margin = new Thickness(size * 0.03, 0, size * 0.03, 0);
            }
        }

        private sealed class Digit : Grid
        {
            private TextBlock shown = Make();
            private TextBlock spare = Make();

            public Digit()
            {
                Children.Add(spare);
                Children.Add(shown);
            }

            public void Set(char digit, bool roll)
            {
                string text = digit.ToString();
                if (shown.Text == text) return;
                bool first = shown.Text.Length == 0;
                (shown, spare) = (spare, shown);
                shown.Text = text;
                double step = shown.FontSize * 0.24;
                roll &= !first;
                Roll(shown, roll ? -step : 0, 0, roll ? 0 : 1, 1, roll ? 360 : 0);
                Roll(spare, 0, step, 1, 0, roll ? 200 : 0);
            }

            public void SetSize(double size)
            {
                foreach (TextBlock text in new[] { shown, spare })
                {
                    text.FontSize = size;
                    text.LineHeight = size * LineHeight;
                }
                // Every digit has the same width, so nothing shifts while it counts.
                Width = size * 0.6;
            }

            private static void Roll(TextBlock text, double fromY, double toY, double from, double to, int ms)
            {
                text.Animate(OpacityProperty, to, ms, from, rate: 60);
                text.RenderTransform.Animate(TranslateTransform.YProperty, toY, ms, fromY, rate: 60);
            }

            private static TextBlock Make()
            {
                var text = new TextBlock
                {
                    FontWeight = FontWeights.SemiBold,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                    RenderTransform = new TranslateTransform()
                };
                Typography.SetNumeralAlignment(text, FontNumeralAlignment.Tabular);
                return text;
            }
        }
    }
}
