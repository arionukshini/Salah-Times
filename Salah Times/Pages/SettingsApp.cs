using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    /// <summary>When Windows shows a notification.</summary>
    internal sealed class NotificationSection : SettingsSection
    {
        public NotificationSection(AppSettings settings)
        {
            StartCard();
            AddSwitch("Kur hyn koha e namazit", "When a prayer time begins", "Njoftim në Windows sapo të hyjë koha.", "A Windows notification as soon as it begins.", settings.NotifyAtTime, value =>
            {
                settings.NotifyAtTime = value;
                App.SettingsChanged();
            });

            var minutes = new PillTabs { PillHeight = 34, PillPadding = 11, VerticalAlignment = VerticalAlignment.Center };
            AutomationProperties.SetName(minutes, Texts.Say("Sa minuta para namazit", "Minutes before the prayer"));
            foreach (int lead in AppSettings.LeadTimes) minutes.Add(lead.ToString(), name: lead + " min");
            minutes.Select(Array.IndexOf(AppSettings.LeadTimes, settings.BeforeMinutes));
            minutes.Selected += index =>
            {
                settings.BeforeMinutes = AppSettings.LeadTimes[index];
                App.SettingsChanged();
            };
            var label = new TextBlock { Foreground = Palette.Muted.Brush(), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 8, 18, 8) };
            Say.Bind(label, TextBlock.TextProperty, "Sa minuta para", "Minutes before");
            var more = new Reveal { Child = new WrapPanel { Margin = new Thickness(0, 0, 0, 14), Children = { label, minutes } } };
            more.Show(settings.NotifyBefore, false);
            AddSwitch("Para kohës së namazit", "Before a prayer time", "Një kujtesë pak më herët.", "A reminder a little earlier.", settings.NotifyBefore, value =>
            {
                settings.NotifyBefore = value;
                more.Show(value);
                App.SettingsChanged();
            });
            Add(more);

            StartCard();
            AddRow("Duatë e ditës", "Daily duas", "Shtyp zilen te një pjesë e ditës: Dua, Duatë e ditës, Ndrysho.", "Press the bell on a part of the day: Dua, Daily duas, Edit.");
            var test = new Button { Style = Find("FillButton"), Foreground = Palette.Sky.Brush(), Padding = new Thickness(20, 0, 20, 0) };
            Say.Bind(test, ContentControl.ContentProperty, "Provo", "Test");
            AddRow("Provo njoftimin", "Test the notification", "Nuk erdhi? Shiko „Mos shqetëso“ në Windows.", "Nothing came? Check “Do not disturb” in Windows.", test);
            test.Click += (sender, args) => App.TestNotification();
        }
    }

    /// <summary>The city of the prayer times.</summary>
    internal sealed class CitySection : SettingsSection
    {
        public CitySection(AppSettings settings, Action<City> setCity)
        {
            AddHeading("Koha e namazit sipas qytetit", "Prayer times by city", "Minuta ndaj orarit bazë të Takvimit.", "Minutes compared to the base Takvimi timetable.");
            foreach (City city in PrayerTimes.Cities)
            {
                var offset = new TextBlock { Text = city.OffsetText, Foreground = Palette.Muted.Brush(), FontWeight = FontWeights.Normal, Margin = new Thickness(0, 0, 10, 0) };
                Typography.SetNumeralAlignment(offset, FontNumeralAlignment.Tabular);
                var row = MakeChoice(city.Name, offset, settings.City == city);
                AutomationProperties.SetName(row, $"{city.Name}, {city.OffsetText}");
                AddOneOf(row, () => settings.City == city, () => setCity(city));
            }
            Children.Add(MakeNote("Burimi: Takvimi 2026, fq. 6.", "Source: Takvimi 2026, page 6."));
        }
    }

    /// <summary>One language for the whole app. The translations of the Quran are chosen in their own part.</summary>
    internal sealed class LanguageSection : SettingsSection
    {
        public LanguageSection(AppSettings settings)
        {
            AddLanguage("Shqip", "Sabahu, Dreka, Ikindia…", false, false);
            AddLanguage("English", "Sabahu, Dreka, Ikindia…", true, false);
            AddLanguage("English", "Fajr, Dhuhr, Asr…", true, true);
            Children.Add(MakeNote("Suret dhe recituesit i kanë gjithmonë emrat anglisht. Përkthimin e Kuranit e zgjedh te Përkthimi.",
                "The surahs and reciters always have their English names. The translation of the Quran is chosen in Translation."));

            void AddLanguage(string name, string prayers, bool english, bool englishPrayers)
            {
                var texts = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis };
                texts.Inlines.Add(new Run(name));
                texts.Inlines.Add(new Run("   " + prayers) { Foreground = Palette.Faint.Brush(), FontWeight = FontWeights.Normal });
                ToggleButton row = MakeChoice(texts, null, IsChosen());
                AutomationProperties.SetName(row, $"{name}, {prayers}");
                AddOneOf(row, IsChosen, () =>
                {
                    settings.English = english;
                    settings.EnglishPrayers = englishPrayers;
                    Texts.Current.Choose(english, englishPrayers);
                    App.SettingsChanged();
                    App.LanguageChanged();
                });

                bool IsChosen() => settings.English == english && (!english || settings.EnglishPrayers == englishPrayers);
            }
        }
    }

    /// <summary>What was downloaded, and a way to delete it.</summary>
    internal sealed class StorageSection : SettingsSection
    {
        private readonly TextBlock recitations = MakeText();
        private readonly TextBlock surahs = MakeText();
        private readonly Button delete = new Button { Style = Find("FillButton"), Padding = new Thickness(20, 0, 20, 0) };

        public StorageSection()
        {
            StartCard();
            AddRow("Recitimet", "Recitations", "Shkarkohen te Recitimet, me shigjetën.", "Download them in Recitations, with the arrow.", recitations);
            AddRow("Suret për lexim", "Surahs to read", "Shkarkohen te leximi i Kuranit, ajet pas ajeti.", "Download them in the Quran reader, verse by verse.", surahs);
            StartCard();
            AddRow("Fshiji të gjitha", "Delete everything", "Mund t'i shkarkosh përsëri kur të duash.", "You can download them again at any time.", delete);
            delete.Click += (sender, args) => AskToDelete();
            Loaded += (sender, args) =>
            {
                App.Downloads.Changed += Show;
                OfflineSurahs.Current.Changed += Show;
                Show();
            };
            Unloaded += (sender, args) =>
            {
                App.Downloads.Changed -= Show;
                OfflineSurahs.Current.Changed -= Show;
            };
        }

        private void Show()
        {
            FileInfo[] files = Downloads.Saved();
            int count = OfflineSurahs.Count(out long bytes);
            recitations.Text = files.Length == 0 ? "0" : $"{files.Length}  ·  {Downloads.Size(files.Sum(file => file.Length))}";
            surahs.Text = bytes == 0 ? "0" : $"{count}  ·  {Downloads.Size(bytes)}";
            delete.IsEnabled = files.Length > 0 || bytes > 0;
            delete.Opacity = delete.IsEnabled ? 1 : 0.45;
            delete.Tag = null;
            delete.Content = Texts.Say("Fshiji", "Delete");
        }

        /// <summary>The first click asks, the second one deletes.</summary>
        private void AskToDelete()
        {
            if (delete.Tag == null)
            {
                delete.Tag = "Asked";
                delete.Content = Texts.Say("Po, fshiji të gjitha", "Yes, delete all");
                return;
            }
            OfflineSurahs.Current.DeleteAll();
            App.Downloads.RemoveAll();
        }

        private static TextBlock MakeText()
        {
            var text = new TextBlock { FontWeight = FontWeights.Medium, Foreground = Palette.Sky.Brush() };
            Typography.SetNumeralAlignment(text, FontNumeralAlignment.Tabular);
            return text;
        }
    }

    /// <summary>What the app does while its window is closed.</summary>
    internal sealed class WindowsSection : SettingsSection
    {
        public WindowsSection(AppSettings settings)
        {
            var warning = new Reveal { Child = MakeNote("Pa këtë, njoftimet vijnë vetëm sa kohë dritarja është e hapur.", "Without this, notifications only come while the window is open.") };
            StartCard();
            AddSwitch("Vazhdo kur mbyllet dritarja", "Keep running when the window is closed", "Butoni X e fsheh aplikacionin te ikonat pranë orës.", "The X button hides the app in the icons next to the clock.", settings.KeepInTray, value =>
            {
                settings.KeepInTray = value;
                Warn(true);
                App.SettingsChanged();
            });
            Add(warning);
            AddSwitch("Hapu bashkë me Windows", "Open together with Windows", "Nis i fshehur sapo të ndizet kompjuteri.", "Starts hidden as soon as the computer turns on.", settings.StartWithWindows, value =>
            {
                settings.StartWithWindows = value;
                App.SettingsChanged();
            });
            Warn(false);

            void Warn(bool animate) => warning.Show(!settings.KeepInTray && (settings.NotifyAtTime || settings.NotifyBefore), animate);
        }
    }

    /// <summary>The version, and where everything in the app comes from.</summary>
    internal sealed class AboutSection : SettingsSection
    {
        public AboutSection()
        {
            StartCard();
            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) };
            texts.Children.Add(new TextBlock { Text = "Salah Times", FontSize = 20, FontWeight = FontWeights.SemiBold });
            texts.Children.Add(new TextBlock { Text = Texts.Say("Versioni ", "Version ") + App.VersionText, Style = Find("Note") });
            Add(new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 10, 0, 10),
                Children = { new Image { Source = new System.Windows.Media.Imaging.BitmapImage(new Uri("pack://application:,,,/Themes/logo.png")), Width = 52, Height = 52 }, texts }
            });

            AddHeading("Burimet", "Sources");
            StartCard();
            AddSource("Kohët e namazit", "Prayer times", "Takvimi 2026", null);
            AddSource("Teksti i Kuranit", "Text of the Quran", "Tanzil Project", "https://tanzil.net");
            AddSource("Përkthimet dhe recitimet", "Translations and recitations", "Quran.com", "https://quran.com");
            AddSource("Duatë", "Duas", "Sahih al-Bukhari, Sahih Muslim", "https://sunnah.com");
            AddSource("Kodi i aplikacionit", "Code of the app", "GitHub", "https://github.com/arionukshini/Salah-Times");
        }

        private void AddSource(string albanian, string english, string name, string link)
        {
            var text = new TextBlock { Text = name, Foreground = Palette.Sky.Brush(), FontWeight = FontWeights.Medium };
            FrameworkElement end = text;
            if (link != null)
            {
                var button = new Button { Style = Find("TextButton"), Content = name, FontWeight = FontWeights.Medium };
                button.Click += (sender, args) => Process.Start(link);
                end = button;
            }
            AddRow(albanian, english, null, null, end);
        }
    }
}
