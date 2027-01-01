using System;
using System.Diagnostics;
using System.Globalization;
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
    /// <summary>The Quran verse by verse, with its sound and its meaning.</summary>
    public partial class QuranReader : UserControl
    {
        private const int StillReading = 120; // seconds without touching anything

        private readonly ReaderSettings settings = ReaderSettings.Current;
        private readonly ReadingLog log = ReadingLog.Current;
        private readonly VersePlayer voice = new VersePlayer(((App)Application.Current).Player);
        private readonly DispatcherTimer clock = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        private readonly TranslationText[] translations = { new TranslationText(), new TranslationText() };
        private Verse verse;
        private bool main; // it is the main recitation, so its place moves along
        private Verse waited; // where that was, right after it was moved here
        private bool listening; // play was pressed, and not stopped since
        private DateTime touched = DateTime.UtcNow;
        private int turn;

        public QuranReader()
        {
            InitializeComponent();
            foreach (TranslationText text in translations) Translations.Children.Add(text);

            Home.Click += (sender, args) => Leave(false);
            Finish.Click += (sender, args) => Leave(true);
            Options.Click += (sender, args) =>
            {
                voice.Stop();
                OptionsWanted?.Invoke();
            };
            Next.Click += (sender, args) => GoOn(PlaysToo);
            Back.Click += (sender, args) => GoBack();
            Play.Click += (sender, args) => TogglePlay();
            Auto.Checked += (sender, args) => SetAuto(true);
            Auto.Unchecked += (sender, args) => SetAuto(false);
            Bookmark.Checked += (sender, args) => SetBookmark(true);
            Bookmark.Unchecked += (sender, args) => SetBookmark(false);
            Save.Click += (sender, args) => SwitchSaved();
            Save.LostKeyboardFocus += (sender, args) => ShowSaved();
            MakeMain.Click += (sender, args) => SwitchMain();
            ClearQuran.Click += (sender, args) => Process.Start($"https://quran.com/{verse.Surah.Number}/{verse.Ayah}?translations=131");
            Hide.Click += (sender, args) =>
            {
                settings.HideHasanat = !settings.HideHasanat;
                settings.Apply();
            };
            Place.Moved += value => JumpTo(QuranText.Find(verse.Surah.Number, (int)Math.Round(value)));
            Place.Label = value => Math.Round(value).ToString(CultureInfo.InvariantCulture);

            clock.Tick += (sender, args) => CountSecond();
            voice.Changed += ShowVoice;
            voice.Ended += VoiceEnded;
            SizeChanged += (sender, args) => Arrange(args.NewSize.Width);
            PreviewMouseMove += (sender, args) => touched = DateTime.UtcNow;
            PreviewMouseWheel += (sender, args) => touched = DateTime.UtcNow;
            IsVisibleChanged += (sender, args) =>
            {
                if (IsVisible) Start();
                else Stop();
            };
        }

        /// <summary>The reading is over. True when the user said so, and false for the way back.</summary>
        internal event Action<bool> Closed;

        internal event Action OptionsWanted;

        /// <summary>What was read since the reading began.</summary>
        internal ReadingDay Session { get; } = new ReadingDay();

        /// <summary>The main recitation came to the end of the Quran, and begins again from the first verse.</summary>
        internal bool Completed { get; private set; }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            touched = DateTime.UtcNow;
            if (verse == null || (Keyboard.FocusedElement is Scrubber && e.Key != Key.Space)) return;
            switch (e.Key)
            {
                case Key.Right: GoOn(PlaysToo); break;
                case Key.Left: GoBack(); break;
                case Key.Space: TogglePlay(); break;
                default: return;
            }
            e.Handled = true;
        }

        protected override void OnPreviewKeyUp(KeyEventArgs e)
        {
            base.OnPreviewKeyUp(e);
            // Or the button that has the focus would be pressed by it as well.
            if (e.Key == Key.Space) e.Handled = true;
        }

        /// <summary>Begins at this verse, or goes on with the main recitation when it is null.</summary>
        internal void Open(Verse chosen)
        {
            Session.Verses = Session.Seconds = 0;
            Session.Hasanat = 0;
            Completed = false;
            listening = false;
            main = chosen == null;
            waited = null;
            verse = null;
            JumpTo(chosen ?? settings.Place);
        }

        /// <summary>The main recitation went on somewhere else, right before it was opened here.</summary>
        internal void Follow()
        {
            if (main && Session.Verses == 0 && !voice.Playing && settings.Place != verse) JumpTo(settings.Place);
            else ShowNumbers();
        }

        /// <summary>To a verse that was chosen. It stays quiet, because it is not the one that comes next.</summary>
        private void JumpTo(Verse chosen)
        {
            voice.Stop();
            GoTo(chosen, 0, false);
        }

        private void Start()
        {
            settings.Changed += Show;
            OfflineSurahs.Current.Changed += ShowSaved;
            NetworkChange.NetworkAddressChanged += NetworkChanged;
            touched = DateTime.UtcNow;
            clock.Start();
            if (verse != null) Show();
            Focus();
        }

        private void Stop()
        {
            settings.Changed -= Show;
            OfflineSurahs.Current.Changed -= ShowSaved;
            NetworkChange.NetworkAddressChanged -= NetworkChanged;
            clock.Stop();
            voice.Stop();
            log.Save();
        }

        private void Leave(bool finished)
        {
            voice.Stop();
            Closed?.Invoke(finished);
        }

        private void NetworkChanged(object sender, EventArgs args) => Dispatcher.BeginInvoke(new Action(() =>
        {
            if (verse != null && Trouble.Visibility == Visibility.Visible) ShowMeaning();
        }));

        // Reading

        /// <summary>Who only reads hears nothing. Once play was pressed, the other verses are played as well.</summary>
        private bool PlaysToo => listening && settings.PlayOnNext;

        /// <summary>This verse was read, and here is the next one.</summary>
        private void GoOn(bool play)
        {
            CountVerse();
            if (verse.Index + 1 < QuranText.Count) GoTo(QuranText.At(verse.Index + 1), 1, play);
            else
            {
                Completed = main;
                if (main) settings.Place = QuranText.At(0);
                settings.Save();
                Leave(true);
            }
        }

        private void GoBack() => GoTo(QuranText.At(verse.Index - 1), -1, PlaysToo);

        private void GoTo(Verse next, int direction, bool play)
        {
            if (next == verse) return;
            verse = next;
            waited = null;
            Again.IsChecked = false; // it was for the other one
            if (main && settings.Place != verse)
            {
                settings.Place = verse;
                settings.Save();
            }
            Show();
            Scroll.ScrollToTop();
            Words.Enter(24 * direction, 0, ms: Motion.Normal);
            Meaning.Enter(24 * direction, 0, ms: Motion.Normal);
            if (play) voice.Play(verse);
            else voice.Stop();
        }

        /// <summary>The main recitation goes on from here, or back to where it was after a second click.</summary>
        private void SwitchMain()
        {
            Verse before = settings.Place;
            settings.Place = waited ?? verse;
            settings.Save();
            main = waited == null;
            waited = main ? before : null;
            ShowMain();
        }

        private void ShowMain()
        {
            Free.Visibility = Seen(!main || waited != null);
            FreeText.Text = main ? Texts.Say("Leximi kryesor tani vazhdon këtej.", "Your main recitation now goes on from here.")
                : Texts.Say($"Leximi kryesor të pret te {ReadingWords.Name(settings.Place)}.", $"Your main recitation waits at {ReadingWords.Name(settings.Place)}.");
            MakeMain.Content = main ? Texts.Say("Ktheje", "Undo") : Texts.Say("Vazhdoje këtu", "Move it here");
        }

        private void CountVerse()
        {
            if (!log.Add(verse, settings.Goal)) return;
            Session.Verses++;
            Session.Hasanat += verse.Hasanat;
        }

        private void CountSecond()
        {
            Window window = Window.GetWindow(this);
            bool reading = voice.Playing || (window?.IsActive == true && (DateTime.UtcNow - touched).TotalSeconds < StillReading);
            if (verse == null || !reading) return;
            log.AddSecond();
            Session.Seconds++;
            ShowNumbers();
            if (Session.Seconds % 30 == 0) log.Save(); // which also sends it to the other devices
        }

        // Listening

        private void TogglePlay()
        {
            listening = !voice.Playing;
            if (listening) voice.Play(verse);
            else voice.Stop();
        }

        /// <summary>The same one again, or the next one, or it waits until the button is pressed.</summary>
        private void VoiceEnded()
        {
            if (Again.IsChecked == true) voice.Play(verse);
            else if (settings.AutoNext) GoOn(true);
        }

        private void SetAuto(bool value)
        {
            if (settings.AutoNext == value) return; // it only follows the settings
            settings.AutoNext = value;
            settings.Apply();
        }

        private void SetBookmark(bool value)
        {
            string mark = verse.Mark;
            if (settings.Bookmarks.Contains(mark) == value) return;
            settings.Bookmarks.Remove(mark);
            if (value) settings.Bookmarks.Insert(0, mark);
            settings.Save();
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

        private void Show()
        {
            Surah surah = verse.Surah;
            SurahName.Text = ReadingWords.Name(surah);
            AyahText.Text = Texts.Say($"{verse.Ayah}/{surah.Ayahs}  |  edhe {ReadingWords.Verses(verse.LeftInSurah)}", $"{verse.Ayah}/{surah.Ayahs}  |  {ReadingWords.Verses(verse.LeftInSurah)} left");
            Basmala.Text = verse.Basmala;
            Basmala.Visibility = Seen(verse.Basmala != null);
            Arabic.Text = verse.Arabic;
            Arabic.FontSize = settings.ArabicSize;
            Arabic.LineHeight = settings.ArabicSize * 2.3; // room for the stop signs, which stand high above the words
            Place.Maximum = Math.Max(2, surah.Ayahs);
            if (!Place.Pulling) Place.Value = verse.Ayah;
            Back.IsEnabled = verse.Index > 0;
            Auto.IsChecked = settings.AutoNext;
            Bookmark.IsChecked = settings.Bookmarks.Contains(verse.Mark);
            Resize(Transliteration, settings.TransliterationSize, settings.TransliterationBold);
            voice.FollowSpeed();
            ShowColors();
            ShowMain();
            ShowNumbers();
            ShowSaved();
            ShowVoice();
            ShowMeaning();
        }

        private void ShowNumbers()
        {
            ReadingDay today = log.Today;
            Hasanat.Text = ReadingWords.Hasanat(today.Hasanat);
            Hide.ToolTip = ReadingWords.HideHasanat;
            AutomationProperties.SetName(Hide, $"{Hasanat.Text} {Texts.Say("hasanate", "hasanat")}. {ReadingWords.HideHasanat}");
            Verses.Text = today.Verses.ToString();
            Time.Text = Recitation.Clock(TimeSpan.FromSeconds(today.Seconds));
            Reward.Text = settings.HideHasanat ? "" : "+" + verse.Hasanat;
            double share = Math.Min(1, (double)today.Verses / settings.Goal);
            GoalBar.Share = share;
            GoalCount.Text = $"{today.Verses}/{settings.Goal}";
            GoalShare.Text = $"{Math.Floor(share * 100)}%";
            JuzText.Text = Texts.Say($"Xhuzi {verse.Juz}: edhe {ReadingWords.Verses(verse.LeftInJuz)}", $"Juz {verse.Juz}: {ReadingWords.Verses(verse.LeftInJuz)} left");
        }

        private void ShowColors()
        {
            ReaderTheme theme = ReaderTheme.Chosen;
            Brush color = theme.Color.Brush();
            FirstGlow.Fill = theme.Glow(false);
            SecondGlow.Fill = theme.Glow(true);
            GoalBar.Fill = Next.Background = color;
            Divider.Fill = theme.Color.Alpha(0.45).Brush();
            Reward.Foreground = Palette.Muted.Brush();
        }

        private async void ShowMeaning()
        {
            int mine = ++turn;
            Translation[] chosen = settings.Translation ? Translation.Chosen : new Translation[0];
            if (!settings.Transliteration && chosen.Length == 0)
            {
                Fill(null, chosen, false);
                return;
            }
            Verse shown = verse;
            Task<VerseTexts> task = Core.Translations.For(shown);
            if (!task.IsCompleted) Fill(null, chosen, false); // the old ones do not belong to this verse
            VerseTexts texts = await task;
            if (mine != turn) return;
            Fill(texts, chosen, texts == null);

            // The part that comes after these, before the reading arrives there.
            if (texts != null) Core.Translations.Prepare(QuranText.At(Math.Min(QuranText.Count - 1, shown.Index + 10)));
        }

        private void Fill(VerseTexts texts, Translation[] chosen, bool offline)
        {
            Transliteration.Text = texts?.Transliteration;
            Transliteration.Visibility = Seen(settings.Transliteration && texts != null);
            for (int i = 0; i < translations.Length; i++)
            {
                bool shown = texts != null && i < chosen.Length;
                translations[i].Visibility = Seen(shown);
                if (shown) translations[i].Show(chosen[i], texts, settings);
            }
            Divider.Visibility = Seen(settings.Transliteration && texts != null && chosen.Length > 0);
            ClearQuran.Visibility = Seen(texts != null && chosen.Length > 0);
            Arrange(ActualWidth);
            if (offline) ShowTrouble(Texts.Say("Nuk ka internet. Përkthimi shfaqet sapo të kthehet lidhja.", "There is no internet. The translation comes as soon as it is back."));
            else if (!voice.Failed) Trouble.Visibility = Visibility.Collapsed;
        }

        private void ShowTrouble(string text)
        {
            TroubleText.Text = text;
            Trouble.Visibility = Visibility.Visible;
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

        private void Arrange(double width)
        {
            bool narrow = width < 640;
            SaveText.Visibility = Seen(!narrow);
            Save.Padding = new Thickness(narrow ? 12 : 16, 0, narrow ? 12 : 16, 0);
            Next.Width = Back.Width = narrow ? 72 : 104;
            Auto.Visibility = Seen(width >= 480);
            // Over the middle of the card, unless the buttons next to it need the room.
            Grid.SetColumn(Numbers, narrow ? 1 : 0);
            Grid.SetColumnSpan(Numbers, narrow ? 1 : 3);
            // Side by side when there is room for both.
            Translations.Columns = width >= 900 && translations[1].Visibility == Visibility.Visible ? 2 : 1;
        }

        private static void Resize(TextBlock text, double size, bool bold)
        {
            text.FontSize = size;
            text.LineHeight = Math.Round(size * 1.55);
            text.FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal;
        }

        private static Visibility Seen(bool value) => value ? Visibility.Visible : Visibility.Collapsed;

        /// <summary>One translation: whose it is, and what it says.</summary>
        private sealed class TranslationText : StackPanel
        {
            private readonly TextBlock name = new TextBlock();
            private readonly TextBlock text = new TextBlock { TextWrapping = TextWrapping.Wrap };

            public TranslationText()
            {
                Visibility = Visibility.Collapsed;
                name.SetResourceReference(StyleProperty, "TranslationName");
                Children.Add(name);
                Children.Add(text);
            }

            public void Show(Translation translation, VerseTexts texts, ReaderSettings settings)
            {
                name.Text = $"{translation.Language}  ·  {translation.Name}";
                text.Text = texts.By(translation);
                Resize(text, settings.TranslationSize, settings.TranslationBold);
            }
        }
    }
}
