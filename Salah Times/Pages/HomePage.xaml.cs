using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    public partial class HomePage : UserControl, IClockPage
    {
        private readonly PrayerCard[] cards;
        private string shown;

        public HomePage()
        {
            InitializeComponent();
            cards = new[] { "IconHaze", "IconSun", "IconSunMedium", "IconSunset", "IconExtra" }
                .Select(icon => new PrayerCard((Geometry)FindResource(icon))).ToArray();
            foreach (PrayerCard card in cards) Cards.Children.Add(card);
            SizeChanged += (sender, args) => Arrange(args.NewSize.Width);
            Loaded += (sender, args) =>
            {
                for (int i = 0; i < cards.Length; i++) cards[i].Appear(i * 45);
            };
        }

        public void Update(DateTime now, City city)
        {
            Prayer next = PrayerTimes.Next(now, city);
            Left.Set(next.At - now);

            // The rest only changes with the minute or the city.
            string key = city.Name + PrayerTimes.Local(now).ToString("g");
            if (key == shown) return;
            shown = key;

            Prayer current = PrayerTimes.Current(now, city);
            Prayer[] today = PrayerTimes.For(now, city);
            bool tomorrow = next.At > today[4].At;
            Date.Text = PrayerTimes.DateLabel(now);
            NextName.Text = next.Name;
            NextTime.Text = (tomorrow ? Texts.Say("nesër në ", "tomorrow at ") : Texts.Say("sot në ", "today at ")) + PrayerTimes.Clock(next.At);
            Sun.Update(now, today, PrayerTimes.ExtrasFor(now, city)[0].From);
            for (int i = 0; i < cards.Length; i++)
            {
                // After midnight it is still the time of last evening's jacia.
                bool isNow = today[i].Id == current?.Id;
                cards[i].Show(isNow ? current : today[i], isNow, today[i].At <= now);
            }
        }

        private void Arrange(double width)
        {
            bool narrow = width < 760;
            Head.Margin = narrow ? new Thickness(22, 20, 22, 0) : new Thickness(32, 26, 32, 0);
            Grid.SetRow(Left, narrow ? 1 : 0);
            Left.HorizontalAlignment = narrow ? HorizontalAlignment.Left : HorizontalAlignment.Right;
            Left.Margin = new Thickness(0, narrow ? 10 : 0, 0, 0);
            Left.SetSize(narrow ? Math.Min(96, (width - 100) / 4.1) : Math.Min(116, width * 0.105));
            Cards.Columns = narrow ? 1 : 5;
            Cards.Gap = narrow ? 8 : 12;
            foreach (PrayerCard card in cards) card.Arrange(narrow);
        }

        private sealed class PrayerCard : LightBorder
        {
            private readonly SolidColorBrush fill = new SolidColorBrush(Palette.Panel);
            private readonly Icon icon;
            private readonly TextBlock name = new TextBlock { FontWeight = FontWeights.Medium, VerticalAlignment = VerticalAlignment.Center };
            private readonly TextBlock time = new TextBlock { FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center };

            public PrayerCard(Geometry geometry)
            {
                icon = new Icon { Data = geometry, Thickness = 1.75 };
                Typography.SetNumeralAlignment(time, FontNumeralAlignment.Tabular);
                Background = fill;
            }

            public void Show(Prayer prayer, bool isNow, bool passed)
            {
                name.Text = prayer.Name;
                time.Text = PrayerTimes.Clock(prayer.At);
                fill.Animate(isNow ? Palette.Accent : Palette.Panel, Motion.Normal);
                name.Foreground = (isNow ? Colors.White : Palette.Muted).Brush();
                time.Foreground = (isNow ? Colors.White : passed ? Palette.Faint : Palette.Ink).Brush();
                icon.Foreground = (isNow ? Colors.White : passed ? Palette.Faint : Palette.Sky).Brush();
            }

            public void Appear(int delay)
            {
                var box = (FrameworkElement)Child;
                box.Enter(delay: delay);
                this.Animate(OpacityProperty, 1, Motion.Normal, 0, delay);
            }

            /// <summary>A tall card in wide windows, a row in narrow ones.</summary>
            public void Arrange(bool row)
            {
                if (Child != null && row == Child is Grid) return;
                (Child as Panel)?.Children.Clear();
                CornerRadius = new CornerRadius(row ? 18 : 24);
                Padding = row ? new Thickness(16, 13, 16, 13) : new Thickness(20);
                Lift = row ? 0 : 4;
                icon.Size = row ? 24 : 28;
                time.FontSize = row ? 24 : 30;
                name.FontSize = row ? 16 : 15;
                Panel panel;
                if (row)
                {
                    panel = new Grid();
                    icon.HorizontalAlignment = HorizontalAlignment.Left;
                    icon.VerticalAlignment = VerticalAlignment.Center;
                    name.Margin = new Thickness(40, 0, 0, 0);
                    time.HorizontalAlignment = HorizontalAlignment.Right;
                }
                else
                {
                    panel = new StackPanel();
                    icon.HorizontalAlignment = HorizontalAlignment.Left;
                    name.Margin = new Thickness(0, 22, 0, 0);
                    time.HorizontalAlignment = HorizontalAlignment.Left;
                }
                panel.Children.Add(icon);
                panel.Children.Add(name);
                panel.Children.Add(time);
                Child = panel;
            }
        }
    }
}
