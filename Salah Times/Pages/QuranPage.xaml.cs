using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    /// <summary>The Quran verse by verse, with its sound and its meaning, and a goal for every day.</summary>
    public partial class QuranPage : UserControl
    {
        private const double SideWidth = 340;
        private const int StillReading = 120; // seconds without touching anything

        private readonly ReaderSettings settings = ReaderSettings.Current;
        private readonly ReadingLog log = ReadingLog.Current;
        private readonly VersePlayer voice = new VersePlayer(((App)Application.Current).Player);
        private readonly DispatcherTimer clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        private readonly ReadingDay session = new ReadingDay();
        private readonly List<DayMark> marks = new List<DayMark>();
        private FrameworkElement view;
        private Verse verse;
        private bool listening; // since it was played for the first time, also while it waits for the button
        private DateTime touched = DateTime.UtcNow;
        private int turn;
        private int span; // today, this week or everything
        private bool filling;

        public QuranPage()
        {
            InitializeComponent();
            view = Reader;
            Reader.Opacity = 0; // until the text is read

            Next.Click += (sender, args) => GoOn(PlaysNext);
            Back.Click += (sender, args) => GoBack();
            Play.Click += (sender, args) => TogglePlay();
            Finish.Click += (sender, args) => End();
            Continue.Click += (sender, args) => HideSummary();
            Leave.Click += (sender, args) =>
            {
                HideSummary();
                session.Verses = session.Seconds = 0;
                session.Hasanat = 0;
                OpenPicker();
            };
            Save.Click += (sender, args) => SwitchSaved();
            Save.LostKeyboardFocus += (sender, args) => ShowSaved();
            ClearQuran.Click += (sender, args) => Process.Start($"https://quran.com/{verse.Surah.Number}/{verse.Ayah}?translations=131");
            Auto.Checked += (sender, args) => SetAuto(true);
            Auto.Unchecked += (sender, args) => SetAuto(false);
            Place.Moved += value => Jump(QuranText.Find(verse.Surah.Number, (int)Math.Round(value)));
            Place.Label = value => Math.Round(value).ToString(CultureInfo.InvariantCulture);

            Choose.Click += (sender, args) => OpenPicker();
            PickerBack.Click += (sender, args) => Show(Reader);
            OpenOptions.Click += (sender, args) => Show(Options);
            OptionsBack.Click += (sender, args) => Show(Reader);
            Kinds.Add(Texts.Say("Suret", "Surahs"));
            Kinds.Add(Texts.Say("Xhuzet", "Juzs"));
            Kinds.Select(0);
            Kinds.Selected += index => ShowKind(index == 1);
            Search.TextChanged += (sender, args) => Filter();
            Search.KeyDown += (sender, args) =>
            {
                if (args.Key == Key.Enter) OpenFound();
            };
            Search.GotKeyboardFocus += (sender, args) => SearchEdge.BorderBrush = Palette.Accent.Brush();
            Search.LostKeyboardFocus += (sender, args) => SearchEdge.BorderBrush = Palette.Line.Brush();

            Span.Add(Texts.Say("Sot", "Today"));
            Span.Add(Texts.Say("Java", "Week"));
            Span.Add(Texts.Say("Gjithsej", "All"));
            Span.Select(0);
            Span.Selected += index =>
            {
                span = index;
                ShowNumbers();
            };
            for (int i = 0; i < 7; i++)
            {
                var mark = new DayMark();
                marks.Add(mark);
                Week.Children.Add(mark);
            }
            AddShortcuts();

            clock.Tick += (sender, args) => CountSecond();
            voice.Changed += ShowVoice;
            voice.Ended += VoiceEnded;
            SizeChanged += (sender, args) => Arrange(args.NewSize.Width);
            PreviewMouseMove += (sender, args) => touched = DateTime.UtcNow;
            PreviewMouseWheel += (sender, args) => touched = DateTime.UtcNow;

            Loaded += (sender, args) => Enter();
            Unloaded += (sender, args) => Exit();
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            touched = DateTime.UtcNow;
            if (Summary.Visibility == Visibility.Visible)
            {
                if (e.Key != Key.Escape) return;
                HideSummary();
            }
            else if (view != Reader)
            {
                if (e.Key != Key.Escape) return;
                Show(Reader);
            }
            else
            {
                if (verse == null || Keyboard.FocusedElement is Scrubber) return;
                switch (e.Key)
                {
                    case Key.Right: GoOn(PlaysNext); break;
                    case Key.Left: GoBack(); break;
                    case Key.Space: TogglePlay(); break;
                    default: return;
                }
            }
            e.Handled = true;
        }

        protected override void OnPreviewKeyUp(KeyEventArgs e)
        {
            base.OnPreviewKeyUp(e);
            // Or the button that has the focus would be pressed by it as well.
            if (e.Key == Key.Space && view == Reader && Summary.Visibility != Visibility.Visible) e.Handled = true;
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.ChangedButton != MouseButton.XButton1 || view == Reader) return;
            Show(Reader);
            e.Handled = true;
        }

        /// <summary>The next verse is heard at once by somebody who is listening.</summary>
        private bool PlaysNext => listening && settings.PlayOnNext;

        private async void Enter()
        {
            settings.Changed += SettingsChanged;
            OfflineSurahs.Current.Changed += ShowSaved;
            NetworkChange.NetworkAddressChanged += NetworkChanged;
            touched = DateTime.UtcNow;
            clock.Start();
            await QuranText.Load();
            if (!IsLoaded) return;
            if (verse == null)
            {
                verse = QuranText.Find(settings.Surah, settings.Ayah);
                Reader.Enter(ms: Motion.Normal);
            }
            ShowVerse();
            ShowLog();
            if (view == Reader) Focus();
            OfflineSurahs.Current.Renew();
        }

        private void Exit()
        {
            settings.Changed -= SettingsChanged;
            OfflineSurahs.Current.Changed -= ShowSaved;
            NetworkChange.NetworkAddressChanged -= NetworkChanged;
            clock.Stop();
            Silence();
            log.Save();
        }

        private void SettingsChanged()
        {
            log.CheckGoal(settings.Goal);
            ShowVerse();
            ShowLog();
        }

        private void NetworkChanged(object sender, EventArgs args) => Dispatcher.BeginInvoke(new Action(() =>
        {
            if (verse != null && Trouble.Visibility == Visibility.Visible) ShowMeaning();
        }));

        // Reading

        /// <summary>This verse was read, and here is the next one.</summary>
        private void GoOn(bool play)
        {
            CountVerse();
            if (verse.Index + 1 < QuranText.Count) GoTo(QuranText.At(verse.Index + 1), 1, play);
            else ShowSummary(); // the whole Quran
        }

        private void GoBack() => GoTo(QuranText.At(verse.Index - 1), -1, PlaysNext);

        /// <summary>To a verse somewhere else. That is not the next one, so it stays quiet.</summary>
        private void Jump(Verse next)
        {
            Silence();
            GoTo(next, 0, false);
        }

        private void GoTo(Verse next, int direction, bool play)
        {
            if (next == verse) return;
            verse = next;
            settings.Surah = verse.Surah.Number;
            settings.Ayah = verse.Ayah;
            settings.Save();
            ShowVerse();
            Scroll.ScrollToTop();
            Words.Enter(24 * direction, 0, ms: Motion.Normal);
            Meaning.Enter(24 * direction, 0, ms: Motion.Normal);
            if (play) voice.Play(verse);
            else voice.Stop();
        }

        private void CountVerse()
        {
            if (!log.Add(verse, settings.Goal)) return;
            session.Verses++;
            session.Hasanat += verse.Hasanat;
            ShowLog();
        }

        private void CountSecond()
        {
            Window window = Window.GetWindow(this);
            bool reading = voice.Playing || (window?.IsActive == true && (DateTime.UtcNow - touched).TotalSeconds < StillReading);
            if (view != Reader || verse == null || !reading) return;
            log.AddSecond();
            session.Seconds++;
            ShowNumbers();
            if (session.Seconds % 30 == 0) log.Save();
        }

        // Listening

        private void TogglePlay()
        {
            if (voice.Playing)
            {
                Silence();
                return;
            }
            listening = true;
            voice.Play(verse);
        }

        private void Silence()
        {
            listening = false;
            voice.Stop();
        }

        private void SetAuto(bool value)
        {
            if (settings.AutoNext == value) return; // it only follows the options
            settings.AutoNext = value;
            settings.Apply();
        }

        /// <summary>Goes on by itself, or waits until the button is pressed.</summary>
        private void VoiceEnded()
        {
            if (settings.AutoNext) GoOn(true);
        }

        private void ShowVoice()
        {
            PlayIcon.Data = (Geometry)FindResource(voice.Playing ? "IconPause" : "IconPlay");
            PlayIcon.Margin = new Thickness(voice.Playing ? 0 : 2, 0, 0, 0);
            AutomationProperties.SetName(Play, voice.Playing ? Texts.Say("Ndalo", "Stop") : Texts.Say("Dëgjo ajetin", "Listen to the verse"));
            PlayBusy.ShowLate(voice.Loading);
            if (voice.Failed) ShowTrouble(Texts.Say("Zëri nuk u ngarkua. Kontrollo internetin dhe provo përsëri.", "The audio could not be loaded. Check the internet and try again."));
            else if (voice.Playing && verse.Index + 1 < QuranText.Count) voice.Prepare(QuranText.At(verse.Index + 1));
        }

        // The verse

        private void ShowVerse()
        {
            if (verse == null) return;
            Surah surah = verse.Surah;
            JuzText.Text = Texts.Say($"Xhuzi {verse.Juz}  ·  edhe {Count(verse.LeftInJuz)}", $"Juz {verse.Juz}  ·  {Count(verse.LeftInJuz)} left");
            SurahName.Text = $"{surah.Number}. {(Texts.Current.EnglishQuran ? surah.English : surah.Albanian)}";
            AyahText.Text = Texts.Say($"{verse.Ayah}/{surah.Ayahs}  |  edhe {Count(verse.LeftInSurah)}", $"{verse.Ayah}/{surah.Ayahs}  |  {Count(verse.LeftInSurah)} left");
            Basmala.Text = verse.Basmala;
            Basmala.Visibility = verse.Basmala == null ? Visibility.Collapsed : Visibility.Visible;
            Arabic.Text = verse.Arabic;
            Arabic.FontSize = settings.ArabicSize;
            Arabic.LineHeight = settings.ArabicSize * 2.3; // room for the stop signs, which stand high above the words
            Place.Maximum = Math.Max(2, surah.Ayahs);
            if (!Place.Pulling) Place.Value = verse.Ayah;
            Back.IsEnabled = verse.Index > 0;
            Reward.Text = "+" + verse.Hasanat;
            Auto.IsChecked = settings.AutoNext;
            Resize(Transliteration, settings.TransliterationSize);
            Resize(English, settings.TranslationSize);
            Resize(Albanian, settings.TranslationSize);
            ShowSaved();
            ShowVoice();
            ShowMeaning();
        }

        private static void Resize(TextBlock text, double size)
        {
            text.FontSize = size;
            text.LineHeight = Math.Round(size * 1.55);
        }

        private async void ShowMeaning()
        {
            int mine = ++turn;
            Translation english = Translation.Of(Translation.English, settings.EnglishBy), albanian = Translation.Of(Translation.Albanian, settings.AlbanianBy);
            EnglishName.Text = "English  ·  " + english.Name;
            AlbanianName.Text = "Shqip  ·  " + albanian.Name;
            Verse shown = verse;
            if (!settings.Transliteration && !settings.English && !settings.Albanian)
            {
                Fill(null, false);
                return;
            }

            Task<VerseTexts> task = Translations.For(shown);
            if (!task.IsCompleted) Fill(null, false); // the old ones do not belong to this verse
            VerseTexts texts = await task;
            if (mine != turn) return;
            Fill(texts, texts == null);

            // The part that comes after these, before the reading arrives there.
            int ahead = Math.Min(QuranText.Count - 1, shown.Index + 10);
            if (texts != null) Translations.Prepare(QuranText.At(ahead));
        }

        private void Fill(VerseTexts texts, bool offline)
        {
            Transliteration.Text = texts?.Transliteration;
            English.Text = texts?.English;
            Albanian.Text = texts?.Albanian;
            Transliteration.Visibility = Seen(settings.Transliteration && texts != null);
            EnglishBox.Visibility = Seen(settings.English && texts != null);
            AlbanianBox.Visibility = Seen(settings.Albanian && texts != null);
            Arrange(ActualWidth);
            Divider.Visibility = Seen(settings.Transliteration && texts != null && (settings.English || settings.Albanian));
            if (offline) ShowTrouble(Texts.Say("Nuk ka internet. Përkthimi shfaqet sapo të kthehet lidhja.", "There is no internet. The translation comes as soon as it is back."));
            else if (!voice.Failed) Trouble.Visibility = Visibility.Collapsed;
        }

        private void ShowTrouble(string text)
        {
            TroubleText.Text = text;
            Trouble.Visibility = Visibility.Visible;
        }

        // The numbers

        private void ShowLog()
        {
            ReadingDay today = log.Today;
            GoalBar.Share = (double)today.Verses / settings.Goal;
            GoalText.Text = $"{today.Verses}/{settings.Goal}";
            bool done = today.Verses >= settings.Goal;
            GoalIcon.Data = (Geometry)FindResource(done ? "IconDone" : "IconGoal");
            GoalName.Text = done ? Texts.Say("Qëllimi u arrit", "Goal reached") : Texts.Say("Qëllimi", "Goal");

            int streak = log.Streak;
            StreakText.Text = streak == 1 ? Texts.Say("1 ditë", "1 day") : Texts.Say($"{streak} ditë radhazi", $"{streak} days in a row");
            StreakNote.Text = today.Goal ? Texts.Say("Qëllimi i sotëm u arrit.", "Today's goal is reached.")
                : streak > 0 ? Texts.Say("Lexo sot, që të vazhdojë.", "Read today to keep it going.")
                : Texts.Say("Fillon kur ta arrish qëllimin.", "It starts when you reach the goal.");
            StreakIcon.Filled = streak > 0;
            StreakIcon.InvalidateVisual();

            DateTime date = ReadingLog.Date, monday = Monday(date);
            for (int i = 0; i < 7; i++)
            {
                DateTime day = monday.AddDays(i);
                marks[i].Show(DayName(day.DayOfWeek), log.On(day)?.Goal == true, day == date);
            }
            ShowNumbers();
        }

        private void ShowNumbers()
        {
            ReadingDay today = log.Today;
            PillHasanat.Text = Short(today.Hasanat);
            PillVerses.Text = today.Verses.ToString();
            PillTime.Text = Recitation.Clock(TimeSpan.FromSeconds(today.Seconds));

            ReadingDay sum = span == 0 ? today : log.Since(span == 1 ? Monday(ReadingLog.Date) : DateTime.MinValue);
            Hasanat.Text = Short(sum.Hasanat);
            Verses.Text = sum.Verses.ToString();
            Time.Text = Length(sum.Seconds);
            PagesRead.Text = sum.Pages.ToString();
        }

        /// <summary>The reading is over. The verse that is open stays the place where it goes on another time.</summary>
        private void End()
        {
            Silence();
            if (session.Verses > 0) ShowSummary();
            else OpenPicker(); // nothing to look back at
        }

        private void ShowSummary()
        {
            Silence();
            int streak = log.Streak;
            SummaryText.Text = log.Today.Goal
                ? Texts.Say($"Qëllimi i sotëm u arrit. {(streak == 1 ? "Dita e parë" : streak + " ditë radhazi")}.", $"Today's goal is reached. {(streak == 1 ? "The first day" : streak + " days in a row")}.")
                : Texts.Say($"Edhe {Count(settings.Goal - log.Today.Verses)} deri te qëllimi i sotëm.", $"{Count(settings.Goal - log.Today.Verses)} to today's goal.");
            SummaryHasanat.Text = Short(session.Hasanat);
            SummaryVerses.Text = session.Verses.ToString();
            SummaryTime.Text = Length(session.Seconds);
            Summary.Visibility = Visibility.Visible;
            Summary.Enter(y: 0, ms: Motion.Normal);
            Leave.Focus();
        }

        private void HideSummary()
        {
            Summary.Animate(OpacityProperty, 0, Motion.Quick, done: () => Summary.Visibility = Visibility.Collapsed);
            Focus();
        }

        // Without internet

        /// <summary>Downloads the surah, stops that, or deletes it again after a second click.</summary>
        private void SwitchSaved()
        {
            OfflineSurahs offline = OfflineSurahs.Current;
            if (offline.Progress(verse.Surah) != null) offline.Cancel(verse.Surah);
            else if (!offline.IsSaved(verse.Surah)) offline.Save(verse.Surah);
            else if (Save.Tag != null) offline.Delete(verse.Surah);
            else
            {
                Save.Tag = "Asked";
                SaveIcon.Data = (Geometry)FindResource("IconTrash");
                SaveText.Text = Texts.Say("Ta fshij?", "Delete it?");
                AutomationProperties.SetName(Save, Texts.Say("Po, fshije suren", "Yes, delete the surah"));
                Save.Focus();
            }
        }

        private void ShowSaved()
        {
            if (verse == null) return;
            OfflineSurahs offline = OfflineSurahs.Current;
            double? progress = offline.Progress(verse.Surah);
            bool saved = offline.IsSaved(verse.Surah);
            Save.Tag = null;
            SaveIcon.Data = (Geometry)FindResource(saved ? "IconSaved" : "IconDownload");
            SaveIcon.Visibility = Seen(progress == null);
            SaveRing.Visibility = Seen(progress != null);
            SaveRing.Share = progress ?? 0;
            SaveText.Text = progress != null ? Math.Floor(progress.Value * 100) + "%"
                : saved ? Texts.Say("E shkarkuar", "Downloaded")
                : offline.Failed ? Texts.Say("Provo përsëri", "Try again")
                : Texts.Say("Shkarko", "Download");
            string name = progress != null ? Texts.Say("Ndalo shkarkimin", "Stop the download")
                : saved ? Texts.Say("Surja lexohet dhe dëgjohet pa internet. Kliko për ta fshirë", "This surah can be read and heard without internet. Click to delete it")
                : Texts.Say("Shkarko suren, për ta lexuar dhe dëgjuar pa internet", "Download the surah, to read and hear it without internet");
            AutomationProperties.SetName(Save, name);
            Save.ToolTip = name;
        }

        // Choosing

        private void Show(FrameworkElement next)
        {
            if (next == view) return;
            FrameworkElement old = view;
            view = next;
            if (next != Reader) Silence();
            old.Visibility = Visibility.Collapsed;
            next.Visibility = Visibility.Visible;
            next.Enter(ms: Motion.Normal);
            if (next == Reader) Focus();
        }

        private void OpenPicker()
        {
            Show(Picker);
            Search.Clear();
            Search.Focus();
            if (SurahList.Children.Count == 0) FillPicker();
            foreach (RadioButton row in SurahList.Children)
            {
                var item = (SurahRow)row.DataContext;
                item.Refresh();
                row.IsChecked = item.Surah == verse.Surah;
            }
        }

        /// <summary>The rows below the window come a few at a time, so it opens at once.</summary>
        private async void FillPicker()
        {
            if (filling) return;
            filling = true;
            foreach (Surah item in Quran.Surahs)
            {
                AddRow(SurahList, new SurahRow(item), QuranText.Find(item.Number, 1));
                if (item.Number > 24 && item.Number % 4 == 0) await Dispatcher.Yield(DispatcherPriority.Background);
            }
            for (int juz = 1; juz <= QuranText.Juzs; juz++)
            {
                Verse first = QuranText.StartOfJuz(juz);
                AddRow(JuzList, new JuzRow(juz, first), first);
                if (juz % 4 == 0) await Dispatcher.Yield(DispatcherPriority.Background);
            }
            Filter();
        }

        private void AddRow(Panel list, object item, Verse first)
        {
            var row = new RadioButton { DataContext = item, GroupName = list == JuzList ? "juz" : "readerSurah", Style = (Style)FindResource("SurahRow"), IsChecked = (item as SurahRow)?.Surah == verse.Surah };
            // A click and not the choice itself, because the one that is open can be chosen again.
            row.Click += (sender, args) => Take((item as SurahRow)?.Surah == verse.Surah ? verse : first);
            list.Children.Add(row);
        }

        private void Take(Verse chosen)
        {
            Show(Reader);
            Jump(chosen);
        }

        private void ShowKind(bool juzs)
        {
            SurahList.Visibility = Seen(!juzs);
            JuzList.Visibility = Seen(juzs);
            Filter();
            PickerScroll.ScrollToTop();
        }

        private void Filter()
        {
            string typed = Search.Text.Trim();
            SearchHint.Visibility = Seen(Search.Text.Length == 0);
            string wanted = Quran.Plain(typed.Split(':')[0]);
            bool any = false;
            foreach (FrameworkElement row in (JuzList.Visibility == Visibility.Visible ? JuzList : SurahList).Children)
            {
                bool match = typed.Length == 0 || (row.DataContext is SurahRow surah ? Fits(surah.Surah, typed, wanted) : ((JuzRow)row.DataContext).Fits(typed, wanted));
                row.Visibility = Seen(match);
                any |= match;
            }
            Nothing.Visibility = Seen(!any && typed.Length > 0);
        }

        /// <summary>Enter opens the first one that was found, or the verse that was typed: 2:255.</summary>
        private void OpenFound()
        {
            string[] parts = Search.Text.Trim().Split(':', ' ', '.');
            bool juzs = JuzList.Visibility == Visibility.Visible;
            if (!juzs && parts.Length == 2 && int.TryParse(parts[0], out int number) && int.TryParse(parts[1], out int ayah) && number >= 1 && number <= Quran.Surahs.Length)
            {
                Take(QuranText.Find(number, ayah));
                return;
            }
            var first = (juzs ? JuzList : SurahList).Children.OfType<RadioButton>().FirstOrDefault(row => row.Visibility == Visibility.Visible);
            if (Search.Text.Trim().Length == 0 || first == null) return;
            if (first.DataContext is SurahRow surah) Take(QuranText.Find(surah.Surah.Number, 1));
            else Take(QuranText.StartOfJuz(((JuzRow)first.DataContext).Number));
        }

        private static bool Fits(Surah surah, string typed, string wanted) =>
            surah.Number.ToString() == typed.Split(':')[0]
            || (wanted.Length > 0 && Quran.Plain($"Surah {surah.English} {surah.Albanian}").Contains(wanted))
            || surah.Arabic.Contains(typed);

        /// <summary>What many read every week or every night.</summary>
        private void AddShortcuts()
        {
            foreach ((int surah, int ayah) in new[] { (18, 1), (36, 1), (67, 1), (56, 1), (32, 1), (55, 1), (2, 255) })
            {
                Surah item = Quran.Surahs[surah - 1];
                string name = ayah > 1 ? Texts.Say("Ajeti Kursi", "Ayat al-Kursi") : Texts.Current.EnglishQuran ? item.English : item.Albanian;
                var button = new Button { Style = (Style)FindResource("FillButton"), Height = 38, Padding = new Thickness(15, 0, 15, 0), Margin = new Thickness(0, 0, 8, 8), Content = name };
                button.Click += (sender, args) => Jump(QuranText.Find(surah, ayah));
                Shortcuts.Children.Add(button);
            }
        }

        private void Arrange(double width)
        {
            bool wide = width >= 1000;
            bool narrow = width < 620;
            Panel home = wide ? Beside : Below;
            if (!home.Children.Contains(Side))
            {
                (wide ? Below : Beside).Children.Remove(Side);
                home.Children.Add(Side);
            }
            Beside.Width = wide ? SideWidth : 0;
            // The two translations stand side by side when there is room for both.
            Both.Columns = width - (wide ? SideWidth : 0) >= 960 && settings.English && settings.Albanian ? 2 : 1;
            Beside.Margin = new Thickness(wide ? 24 : 0, 0, 0, 0);
            // Below the verse it is part of the page that scrolls already.
            Side.VerticalScrollBarVisibility = wide ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled;
            ChooseText.Visibility = Seen(!narrow);
            Choose.Padding = Save.Padding = new Thickness(narrow ? 12 : 16, 0, narrow ? 12 : 16, 0);
            SaveText.Visibility = Seen(!narrow);
            PickerHead.Width = Math.Min(Sizes.PageWidth, Math.Max(0, width - 40));
        }

        // Words and numbers

        private static Visibility Seen(bool value) => value ? Visibility.Visible : Visibility.Collapsed;

        private static string Count(int verses) => verses == 1 ? Texts.Say("1 ajet", "1 verse") : verses + Texts.Say(" ajete", " verses");

        /// <summary>1390, 10.9K, 1.2M.</summary>
        private static string Short(long number) => number < 10000 ? number.ToString()
            : number < 1000000 ? (Math.Floor(number / 100.0) / 10).ToString("0.#", CultureInfo.InvariantCulture) + "K"
            : (Math.Floor(number / 100000.0) / 10).ToString("0.#", CultureInfo.InvariantCulture) + "M";

        private static string Length(int seconds) => seconds < 60 ? seconds + " s"
            : seconds < 3600 ? seconds / 60 + " min"
            : $"{seconds / 3600} {Texts.Say("orë", "h")} {seconds / 60 % 60} min";

        private static DateTime Monday(DateTime date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

        private static string DayName(DayOfWeek day) => Texts.Say("DHMMEPS", "SMTWTFS").Substring((int)day, 1);

        /// <summary>A surah in the list, which also says when it can be read without internet.</summary>
        private sealed class SurahRow : INotifyPropertyChanged
        {
            public SurahRow(Surah surah) => Surah = surah;

            public event PropertyChangedEventHandler PropertyChanged;

            public Surah Surah { get; }
            public int Number => Surah.Number;
            public string Name => Surah.Name;
            public string Note => OfflineSurahs.Current.IsSaved(Surah) ? $"{Surah.Note}  ·  {Texts.Say("e shkarkuar", "downloaded")}" : Surah.Note;
            public string Arabic => Surah.Arabic;

            public void Refresh() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Note)));
        }

        /// <summary>A juz in the list. It looks like a surah there.</summary>
        private sealed class JuzRow
        {
            public JuzRow(int number, Verse first)
            {
                Number = number;
                Name = Texts.Say("Xhuzi ", "Juz ") + number;
                Note = $"{(Texts.Current.EnglishQuran ? first.Surah.English : first.Surah.Albanian)} {first.Ayah}";
                Arabic = first.Surah.Arabic;
            }

            public int Number { get; }
            public string Name { get; }
            public string Note { get; }
            public string Arabic { get; }

            public bool Fits(string typed, string wanted) => Number.ToString() == typed || (wanted.Length > 0 && Quran.Plain(Name + Note).Contains(wanted));
        }

        /// <summary>One day of the week: its letter in a circle, which is full when the goal was reached.</summary>
        private sealed class DayMark : Border
        {
            private readonly TextBlock text = new TextBlock { FontSize = 13, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };

            public DayMark()
            {
                Width = Height = 34;
                CornerRadius = new CornerRadius(17);
                BorderThickness = new Thickness(1.5);
                Child = text;
            }

            public void Show(string letter, bool done, bool today)
            {
                text.Text = letter;
                text.Foreground = (done ? Colors.White : today ? Palette.Sky : Palette.Faint).Brush();
                Background = done ? Palette.Accent.Brush() : null;
                BorderBrush = (done || today ? Palette.Accent : Palette.Line).Brush();
            }
        }
    }
}
