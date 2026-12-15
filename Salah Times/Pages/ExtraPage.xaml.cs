using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    public partial class ExtraPage : UserControl, IClockPage
    {
        private static readonly string[] Icons = { "IconSunrise", "IconSun", "IconMoon", "IconExtra", "IconSparkles" };
        private readonly ExtraCard[] cards = new ExtraCard[5];
        private string shown;

        public ExtraPage()
        {
            InitializeComponent();
            for (int i = 0; i < cards.Length; i++)
            {
                cards[i] = new ExtraCard((Geometry)FindResource(Icons[i]), night: i >= 2);
                (i < 2 ? Day : Night).Children.Add(cards[i]);
            }
            StartName.Text = PrayerTimes.NameOf(PrayerId.Akshami) + "  ";
            EndName.Text = PrayerTimes.NameOf(PrayerId.Sabahu) + "  ";
            SizeChanged += (sender, args) => Arrange(args.NewSize.Width);
            Loaded += (sender, args) =>
            {
                for (int i = 0; i < cards.Length; i++) cards[i].Child.Enter(delay: i * 45);
            };
        }

        public void Update(DateTime now, City city)
        {
            string key = city.Name + PrayerTimes.Local(now).ToString("g");
            if (key == shown) return;
            shown = key;

            Extra[] extras = PrayerTimes.ExtrasFor(now, city);
            for (int i = 0; i < cards.Length; i++) cards[i].Show(extras[i]);

            (DateTime akshami, DateTime sabahu) = PrayerTimes.NightFor(now, city);
            Start.Text = PrayerTimes.Clock(akshami);
            End.Text = PrayerTimes.Clock(sabahu);
            Progress.Set((now - akshami).TotalMinutes / (sabahu - akshami).TotalMinutes);
        }

        private void Arrange(double width)
        {
            bool narrow = width < 760;
            Day.Columns = narrow ? 1 : 2;
            Day.Gap = narrow ? 8 : 16;
            Night.Columns = narrow ? 1 : 3;
            Night.Gap = narrow ? 8 : 12;
            NightPanel.Padding = narrow ? new Thickness(16, 18, 16, 16) : new Thickness(28, 24, 28, 28);
            NightPanel.Margin = new Thickness(0, narrow ? 8 : 16, 0, 0);
            foreach (ExtraCard card in cards) card.Arrange(narrow);
        }

        private sealed class ExtraCard : LightBorder
        {
            private readonly bool night;
            private readonly SolidColorBrush tileFill = new SolidColorBrush(Palette.Accent.Alpha(0.15));
            private readonly SolidColorBrush iconColor = new SolidColorBrush(Palette.Sky);
            private readonly Border tile;
            private readonly StackPanel text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            private readonly TextBlock name = new TextBlock { FontSize = 16, FontWeight = FontWeights.Medium };
            private readonly TextBlock note = new TextBlock { FontSize = 14, Foreground = Palette.Faint.Brush(), TextWrapping = TextWrapping.Wrap };
            private readonly TextBlock time = new TextBlock { FontWeight = FontWeights.SemiBold, Foreground = Palette.Sky.Brush(), VerticalAlignment = VerticalAlignment.Center };
            private bool? tall;

            public ExtraCard(Geometry geometry, bool night)
            {
                this.night = night;
                Background = (night ? Palette.Night.Alpha(0.4) : Palette.Panel).Brush();
                CornerRadius = new CornerRadius(night ? 20 : 24);
                tile = new Border
                {
                    CornerRadius = new CornerRadius(16),
                    Background = tileFill,
                    HorizontalAlignment = HorizontalAlignment.Left,
                    VerticalAlignment = VerticalAlignment.Center,
                    Child = new Icon { Data = geometry, Thickness = 1.75, Size = 24, Foreground = iconColor, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                };
                Typography.SetNumeralAlignment(time, FontNumeralAlignment.Tabular);
                text.Children.Add(name);
                text.Children.Add(note);
            }

            public void Show(Extra extra)
            {
                name.Text = extra.Name;
                note.Text = extra.Note;
                time.Text = extra.Clock;
            }

            /// <summary>Night cards stand upright in wide windows; everything else is a row.</summary>
            public void Arrange(bool narrow)
            {
                bool upright = night && !narrow;
                Padding = new Thickness(narrow ? 14 : 20);
                tile.Width = tile.Height = narrow ? 44 : 48;
                time.FontSize = narrow ? 20 : 26;
                if (tall == upright) return;
                tall = upright;

                (Child as Grid)?.Children.Clear();
                var grid = new Grid();
                if (upright)
                {
                    for (int i = 0; i < 3; i++) grid.RowDefinitions.Add(new RowDefinition { Height = i == 1 ? new GridLength(1, GridUnitType.Star) : GridLength.Auto });
                    Grid.SetRow(text, 1);
                    Grid.SetRow(time, 2);
                    Grid.SetColumn(text, 0);
                    Grid.SetColumn(time, 0);
                    text.Margin = new Thickness(0, 14, 0, 12);
                    text.VerticalAlignment = VerticalAlignment.Top;
                }
                else
                {
                    for (int i = 0; i < 3; i++) grid.ColumnDefinitions.Add(new ColumnDefinition { Width = i == 1 ? new GridLength(1, GridUnitType.Star) : GridLength.Auto });
                    Grid.SetColumn(text, 1);
                    Grid.SetColumn(time, 2);
                    Grid.SetRow(text, 0);
                    Grid.SetRow(time, 0);
                    text.Margin = new Thickness(14, 0, 14, 0);
                    text.VerticalAlignment = VerticalAlignment.Center;
                }
                grid.Children.Add(tile);
                grid.Children.Add(text);
                grid.Children.Add(time);
                Child = grid;
            }

            protected override void OnMouseEnter(MouseEventArgs e)
            {
                base.OnMouseEnter(e);
                tileFill.Animate(Palette.Accent);
                iconColor.Animate(Colors.White);
            }

            protected override void OnMouseLeave(MouseEventArgs e)
            {
                base.OnMouseLeave(e);
                tileFill.Animate(Palette.Accent.Alpha(0.15), Motion.Normal);
                iconColor.Animate(Palette.Sky, Motion.Normal);
            }
        }
    }
}
