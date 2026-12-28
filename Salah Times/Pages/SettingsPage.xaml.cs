using System;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    /// <summary>All settings of the app.</summary>
    public partial class SettingsPage : UserControl
    {
        private const string CityKey = "city";

        private bool choosing;

        public SettingsPage(AppSettings settings, Action<City> setCity)
        {
            InitializeComponent();
            Say.Bind(Board.Heading, TextBlock.TextProperty, "Cilësimet", "Settings");

            Board.Group("Namazi", "Prayer");
            Board.Add("notifications", "Njoftimet", "Notifications", "IconBell", Color.FromRgb(0xE0, 0x3E, 0x52), "kujtesë minuta para alarm reminder minutes before test provo", () => new NotificationSection(settings));
            Board.Add(CityKey, "Qyteti", "City", "IconPin", Color.FromRgb(0x0E, 0x94, 0x9E), "prishtina ferizaj gjilani presheva podujeva sharri vushtrria takvimi", () => new CitySection(settings, Choose));
            Board.AddReadingParts();
            Board.Group("Aplikacioni", "The app");
            Board.Add("language", "Gjuha", "Language", "IconGlobe", Color.FromRgb(0x8A, 0x4F, 0xD8), "anglisht shqip english albanian emrat names sure surah duatë namazet", () => new LanguageSection(settings));
            Board.Add("storage", "Shkarkimet", "Downloads", "IconStorage", Color.FromRgb(0x3B, 0x6F, 0xD6), "fshij delete hapësira disk space offline pa internet sure surah recitime", () => new StorageSection());
            Board.Add("windows", "Në sfond", "In the background", "IconWindow", Color.FromRgb(0x4C, 0x63, 0x7D), "windows ora tray startup nis mbyll dritarja close window", () => new WindowsSection(settings));
            Board.Add("about", "Rreth aplikacionit", "About the app", "IconInfo", Color.FromRgb(0x2F, 0x86, 0x5A), "versioni version burimet sources tanzil quran.com github", () => new AboutSection());

            void Choose(City city)
            {
                choosing = true;
                setCity(city);
                choosing = false;
            }
        }

        /// <summary>The city was changed in the top bar.</summary>
        public void ShowCity()
        {
            if (!choosing) Board.Refresh(CityKey); // or the list would be made anew under the mouse
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            if (e.Key == Key.Escape && Board.GoBack()) e.Handled = true;
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.ChangedButton == MouseButton.XButton1 && Board.GoBack()) e.Handled = true;
        }
    }
}
