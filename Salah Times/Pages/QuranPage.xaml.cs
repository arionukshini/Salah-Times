using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    public partial class QuranPage : UserControl
    {
        private FrameworkElement view;
        private Surah surah;
        private Reciter reciter;

        public QuranPage()
        {
            InitializeComponent();
            view = Sections;

            BySurah.DataContext = new Section(Texts.Say("Sipas sures", "By surah"), Quran.Surahs.Length + Texts.Say(" sure", " surahs"), "السور", 1, (Geometry)FindResource("IconQuran"));
            ByReciter.DataContext = new Section(Texts.Say("Sipas recituesit", "By reciter"), Quran.Reciters.Length + Texts.Say(" recitues", " reciters"), "القراء", 5, (Geometry)FindResource("IconAudio"));
            MyRecitations.DataContext = new Section(Texts.Say("Recitimet", "Recitations"), Texts.Say("Të zgjedhura, edhe pa internet", "Hand-picked, also without internet"), "التلاوات", 3, (Geometry)FindResource("IconHeadphones"));
            BySurah.Click += (sender, args) => Open(SurahView);
            ByReciter.Click += (sender, args) => Open(ReciterView);
            MyRecitations.Click += (sender, args) => Open(RecitationView);
            RecitationView.Closed += () => Open(Sections);
            SurahBack.Click += (sender, args) => Open(Sections);
            ReciterBack.Click += (sender, args) => Open(Sections);

            Search.TextChanged += (sender, args) => Filter();
            Search.GotKeyboardFocus += (sender, args) => SearchEdge.BorderBrush = Palette.Accent.Brush();
            Search.LostKeyboardFocus += (sender, args) => SearchEdge.BorderBrush = Palette.Line.Brush();
            SearchClear.Click += (sender, args) =>
            {
                Search.Clear();
                Search.Focus();
            };

            ChosenSurah.Click += (sender, args) => Open(SurahView);
            ChosenReciter.Click += (sender, args) => Open(ReciterView);
            PlayerClose.Click += (sender, args) => ClearChoice();
            SizeChanged += (sender, args) => Arrange(args.NewSize.Width);
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            if (e.Key == Key.Escape && view != Sections)
            {
                Open(Sections);
                e.Handled = true;
            }
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.ChangedButton == MouseButton.XButton1) Open(Sections);
        }

        private void Open(FrameworkElement next)
        {
            if (next == view) return;
            if (next == SurahView && SurahList.Children.Count == 0) FillSurahs();
            if (next == ReciterView && ReciterList.Children.Count == 0) FillReciters();

            FrameworkElement old = view;
            view = next;
            bool deeper = old == Sections;
            old.IsHitTestVisible = false;
            Zoom(old, 1, deeper ? 0.97 : 1.02, 1, 0, Motion.Quick, () =>
            {
                if (view != old) old.Visibility = Visibility.Collapsed;
            });
            next.Visibility = Visibility.Visible;
            next.IsHitTestVisible = true;
            Zoom(next, deeper ? 0.97 : 1.02, 1, 0, 1, Motion.Normal, null);
            if (next == SurahView) Search.Focus();
            if (next == RecitationView) RecitationView.Open();
        }

        private static void Zoom(FrameworkElement element, double fromScale, double toScale, double fromOpacity, double toOpacity, int ms, Action done)
        {
            var scale = new ScaleTransform(fromScale, fromScale);
            element.RenderTransformOrigin = new Point(0.5, 0.5);
            element.RenderTransform = scale;
            scale.Animate(ScaleTransform.ScaleXProperty, toScale, ms);
            scale.Animate(ScaleTransform.ScaleYProperty, toScale, ms);
            element.Animate(OpacityProperty, toOpacity, ms, fromOpacity, done: done);
        }

        private void FillSurahs()
        {
            foreach (Surah item in Quran.Surahs)
            {
                var row = new RadioButton { DataContext = item, GroupName = "surah", Style = (Style)FindResource("SurahRow"), IsChecked = item == surah };
                row.Checked += (sender, args) =>
                {
                    surah = item;
                    ShowChoice();
                };
                SurahList.Children.Add(row);
            }
        }

        private void FillReciters()
        {
            for (int i = 0; i < Quran.Reciters.Length; i++)
            {
                Reciter item = Quran.Reciters[i];
                var card = new RadioButton { DataContext = item, Tag = i + 2, GroupName = "reciter", Style = (Style)FindResource("ReciterCard"), IsChecked = item == reciter };
                card.Checked += (sender, args) =>
                {
                    reciter = item;
                    ShowChoice();
                };
                ReciterList.Children.Add(card);
                card.Enter(delay: i * 30);
            }
        }

        private void Filter()
        {
            string typed = Search.Text.Trim();
            string wanted = Quran.Plain(typed);
            bool any = false;
            foreach (FrameworkElement row in SurahList.Children)
            {
                var item = (Surah)row.DataContext;
                bool match = typed.Length == 0
                    || item.Number.ToString() == typed
                    || (wanted.Length > 0 && Quran.Plain($"Surah {item.English} {item.Albanian}").Contains(wanted))
                    || item.Arabic.Contains(typed);
                row.Visibility = match ? Visibility.Visible : Visibility.Collapsed;
                any |= match;
            }
            SearchHint.Visibility = Search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            SearchClear.Visibility = Search.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            NoSurah.Visibility = any ? Visibility.Collapsed : Visibility.Visible;
            NoSurah.Text = Texts.Say($"Nuk ka sure me emrin „{typed}“.", $"There is no surah called “{typed}”.");
            SurahScroll.ScrollToTop();
        }

        private void ShowChoice()
        {
            Fill(ChosenSurah, surah?.Name, Texts.Say("Zgjidh suren", "Choose a surah"));
            Fill(ChosenReciter, reciter?.Name, Texts.Say("Zgjidh recituesin", "Choose a reciter"));
            if (Player.Visibility == Visibility.Visible) return;
            Player.Visibility = Visibility.Visible;
            Player.Enter(y: 100);
            MakeRoom(84);
        }

        private void ClearChoice()
        {
            surah = null;
            reciter = null;
            foreach (RadioButton item in SurahList.Children.OfType<RadioButton>().Concat(ReciterList.Children.OfType<RadioButton>())) item.IsChecked = false;
            Player.RenderTransform.Animate(TranslateTransform.YProperty, 100);
            Player.Animate(OpacityProperty, 0, done: () =>
            {
                if (surah == null && reciter == null) Player.Visibility = Visibility.Collapsed;
            });
            MakeRoom(0);
        }

        /// <summary>Lets the last rows scroll up above the bar.</summary>
        private void MakeRoom(double height)
        {
            var margin = new Thickness(20, 10, 20, 24 + height);
            SurahList.Margin = margin;
            ReciterList.Margin = margin;
            SectionPanel.Margin = new Thickness(20, 4, 20, 24 + height);
        }

        private void Arrange(double width)
        {
            bool narrow = width < 700;
            bool stacked = width < 920;
            FirstSections.Vertical = stacked;
            GrowPanel.SetGrow(FirstSections, stacked ? 2 : 1.6);
            BySurah.FontSize = ByReciter.FontSize = MyRecitations.FontSize = width < 1000 ? 40 : 58; // the Arabic word
            SectionPanel.Gap = FirstSections.Gap = narrow ? 12 : 16;
            ReciterList.Columns = width < 480 ? 2 : 0;
            ReciterList.Gap = narrow ? 12 : 18;
            SurahHead.Width = ReciterHead.Width = Math.Min(1180, Math.Max(0, width - 40));
            SearchBox.Width = width < 620 ? Math.Max(200, width - 40) : 300;
            Soon.Text = width < 620 ? Texts.Say("Së shpejti", "Soon") : Texts.Say("Audio së shpejti", "Audio coming soon");
            Dot.Visibility = width < 620 ? Visibility.Collapsed : Visibility.Visible;
        }

        private static void Fill(Button button, string chosen, string empty)
        {
            button.Content = new TextBlock { Text = chosen ?? empty, TextTrimming = TextTrimming.CharacterEllipsis };
            button.SetResourceReference(ForegroundProperty, chosen == null ? "Sky" : "Ink");
        }

        private sealed class Section
        {
            public Section(string title, string note, string arabic, int seed, Geometry icon)
            {
                Title = title;
                Note = note;
                Arabic = arabic;
                Seed = seed;
                Icon = icon;
            }

            public string Title { get; }
            public string Note { get; }
            public string Arabic { get; }
            public int Seed { get; }
            public Geometry Icon { get; }
        }
    }
}
