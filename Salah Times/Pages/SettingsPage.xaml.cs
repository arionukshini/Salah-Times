using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    public partial class SettingsPage : UserControl
    {
        private const double CityRowHeight = 48;

        private readonly AppSettings settings;
        private readonly App app = (App)Application.Current;
        private readonly SolidColorBrush[] cityColors = new SolidColorBrush[PrayerTimes.Cities.Length];
        private readonly RadioButton[] cityRows = new RadioButton[PrayerTimes.Cities.Length];

        public SettingsPage(AppSettings settings, Action<City> setCity)
        {
            this.settings = settings;
            InitializeComponent();

            Bind(AtTime, settings.NotifyAtTime, value => settings.NotifyAtTime = value);
            Bind(Before, settings.NotifyBefore, value => settings.NotifyBefore = value);
            Bind(Tray, settings.KeepInTray, value => settings.KeepInTray = value);
            Bind(Startup, settings.StartWithWindows, value => settings.StartWithWindows = value);
            Bind(EnglishQuran, settings.EnglishQuran, value => settings.EnglishQuran = value);
            Bind(EnglishPrayers, settings.EnglishPrayers, value => settings.EnglishPrayers = value);
            Bind(EnglishDuas, settings.EnglishDuas, value => settings.EnglishDuas = value);
            Bind(EnglishText, settings.EnglishText, value => settings.EnglishText = value);
            foreach (Switch part in new[] { EnglishQuran, EnglishPrayers, EnglishDuas, EnglishText })
            {
                part.Checked += (sender, args) => LanguageChanged();
                part.Unchecked += (sender, args) => LanguageChanged();
            }

            foreach (int minutes in AppSettings.LeadTimes) Minutes.Add(minutes.ToString(), name: minutes + " min");
            Minutes.Select(Array.IndexOf(AppSettings.LeadTimes, settings.BeforeMinutes));
            Minutes.Selected += index =>
            {
                settings.BeforeMinutes = AppSettings.LeadTimes[index];
                app.SettingsChanged();
            };

            Test.Click += (sender, args) =>
            {
                app.TestNotification();
                TestHint.Visibility = Visibility.Visible;
            };

            DeleteSaved.Click += (sender, args) => AskToDelete();
            Loaded += (sender, args) =>
            {
                app.Downloads.Changed += ShowSaved;
                ShowSaved();
            };
            Unloaded += (sender, args) => app.Downloads.Changed -= ShowSaved;

            for (int i = 0; i < cityRows.Length; i++) AddCity(i, setCity);
            ShowCity();
            ShowExtras(false);
            VersionLine.Text = "Salah Times " + App.VersionText;
            SizeChanged += (sender, args) => Arrange(args.NewSize.Width);
        }

        private void LanguageChanged()
        {
            app.LanguageChanged();
            ShowSaved();
        }

        /// <summary>Follows the city, also when it was changed in the top bar.</summary>
        public void ShowCity()
        {
            int chosen = Array.IndexOf(PrayerTimes.Cities, settings.City);
            cityRows[chosen].IsChecked = true;
            CityMark.Animate(Canvas.TopProperty, chosen * CityRowHeight + 2, IsLoaded ? Motion.Normal : 0, IsLoaded ? (double?)null : 0);
            for (int i = 0; i < cityColors.Length; i++) cityColors[i].Animate(i == chosen ? Colors.White : Palette.Muted);
        }

        private void ShowSaved()
        {
            FileInfo[] files = Downloads.Saved();
            int surahs = OfflineSurahs.Count(out long bytes); // to read, verse by verse
            string count = string.Join(", ", new[]
            {
                files.Length == 0 ? null : files.Length == 1 ? Texts.Say("1 recitim", "1 recitation") : files.Length + Texts.Say(" recitime", " recitations"),
                surahs == 0 ? null : surahs == 1 ? Texts.Say("1 sure për lexim", "1 surah to read") : surahs + Texts.Say(" sure për lexim", " surahs to read")
            }.Where(part => part != null));
            bool nothing = files.Length == 0 && bytes == 0;
            if (count.Length == 0) count = Texts.Say("Shkarkime të papërfunduara", "Unfinished downloads");
            SavedText.Text = nothing
                ? Texts.Say("Ende asnjë. Shkarkoji te Recitimet, për t'i dëgjuar edhe pa internet.", "None yet. Download them in Recitations, to hear them without internet too.")
                : $"{count}, {Downloads.Size(files.Sum(file => file.Length) + bytes)}. {Texts.Say("Luhen edhe pa internet.", "They play without internet too.")}";
            DeleteSaved.Visibility = nothing ? Visibility.Collapsed : Visibility.Visible;
            DeleteSaved.Tag = null;
            DeleteSaved.Content = Texts.Say("Fshiji", "Delete");
        }

        /// <summary>The first click asks, the second one deletes.</summary>
        private void AskToDelete()
        {
            if (DeleteSaved.Tag != null)
            {
                OfflineSurahs.Current.DeleteAll();
                app.Downloads.RemoveAll();
                return;
            }
            DeleteSaved.Tag = "Asked";
            DeleteSaved.Content = Texts.Say("Po, fshiji të gjitha", "Yes, delete all");
        }

        private void Bind(Switch control, bool value, Action<bool> change)
        {
            control.IsChecked = value;
            control.Checked += (sender, args) => Changed(true);
            control.Unchecked += (sender, args) => Changed(false);

            void Changed(bool on)
            {
                change(on);
                ShowExtras(true);
                app.SettingsChanged();
            }
        }

        private void ShowExtras(bool animate)
        {
            MinutesRow.Show(settings.NotifyBefore, animate);
            TrayWarning.Show(!settings.KeepInTray && (settings.NotifyAtTime || settings.NotifyBefore), animate);
        }

        private void AddCity(int index, Action<City> setCity)
        {
            City city = PrayerTimes.Cities[index];
            var offset = new TextBlock { Text = city.OffsetText, HorizontalAlignment = HorizontalAlignment.Right, Opacity = 0.8, FontWeight = FontWeights.Normal };
            Typography.SetNumeralAlignment(offset, FontNumeralAlignment.Tabular);
            var content = new Grid { Width = double.NaN };
            content.Children.Add(new TextBlock { Text = city.Name });
            content.Children.Add(offset);

            SolidColorBrush color = cityColors[index] = new SolidColorBrush(Palette.Muted);
            var row = cityRows[index] = new RadioButton
            {
                Style = (Style)FindResource("CityRow"),
                GroupName = "city",
                Height = CityRowHeight,
                Foreground = color,
                Content = content
            };
            System.Windows.Automation.AutomationProperties.SetName(row, $"{city.Name}, {city.OffsetText}");
            row.Checked += (sender, args) => setCity(city);
            row.MouseEnter += (sender, args) =>
            {
                if (settings.City != city) color.Animate(Palette.Ink);
            };
            row.MouseLeave += (sender, args) => color.Animate(settings.City == city ? Colors.White : Palette.Muted);
            CityRows.Children.Add(row);
        }

        /// <summary>
        /// Three columns, or two with the first two groups in one of them, or everything one under the other.
        /// </summary>
        private void Arrange(double width)
        {
            int columns = width < 900 ? 1 : width < 1280 ? 2 : 3;
            Second.Width = new GridLength(columns > 1 ? 1 : 0, GridUnitType.Star);
            Third.Width = new GridLength(columns > 2 ? 1 : 0, GridUnitType.Star);
            Place(Middle, columns > 2 ? 1 : 0, columns > 2 ? 0 : 1);
            Place(More, columns - 1, columns > 1 ? 0 : 2);
            Grid.SetRowSpan(More, columns == 2 ? 2 : 1);
        }

        private static void Place(FrameworkElement group, int column, int row)
        {
            Grid.SetColumn(group, column);
            Grid.SetRow(group, row);
            group.Margin = new Thickness(column > 0 ? 16 : 0, row > 0 ? 16 : 0, 0, 0);
        }
    }
}
