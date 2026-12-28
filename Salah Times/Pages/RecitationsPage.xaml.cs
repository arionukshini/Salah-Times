using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    /// <summary>
    /// Three ways to something to listen to: a surah and then who recites it, a reciter and then the surah,
    /// or the hand-picked recordings.
    /// </summary>
    public partial class RecitationsPage : UserControl
    {
        private const int FirstRows = 24;

        private readonly App app = (App)Application.Current;
        private readonly RecitationsView oneReciter = new RecitationsView(picked: false) { Visibility = Visibility.Collapsed };
        private FrameworkElement view;
        private Surah surah; // chosen before the reciter

        public RecitationsPage()
        {
            InitializeComponent();
            Views.Children.Add(oneReciter);
            view = Sections;

            BySurah.DataContext = new Section(Texts.Say("Sipas sures", "By surah"), Quran.Surahs.Length + Texts.Say(" sure", " surahs"), "السور", 1, (Geometry)FindResource("IconQuran"));
            ByReciter.DataContext = new Section(Texts.Say("Sipas recituesit", "By reciter"), Quran.Reciters.Length + Texts.Say(" recitues", " reciters"), "القراء", 5, (Geometry)FindResource("IconReciter"));
            MyRecitations.DataContext = new Section(Texts.Say("Recitimet", "Recitations"), Texts.Say("Të zgjedhura, edhe pa internet", "Hand-picked, also without internet"), "التلاوات", 3, (Geometry)FindResource("IconHeadphones"));
            BySurah.Click += (sender, args) => Open(SurahView);
            ByReciter.Click += (sender, args) => ChooseReciter(null);
            MyRecitations.Click += (sender, args) => Open(RecitationView);
            RecitationView.Closed += GoBack;
            oneReciter.Closed += GoBack;
            SurahBack.Click += (sender, args) => GoBack();
            ReciterBack.Click += (sender, args) => GoBack();

            Search.TextChanged += (sender, args) => Filter();
            Search.GotKeyboardFocus += (sender, args) => SearchEdge.BorderBrush = Palette.Accent.Brush();
            Search.LostKeyboardFocus += (sender, args) => SearchEdge.BorderBrush = Palette.Line.Brush();
            SearchClear.Click += (sender, args) =>
            {
                Search.Clear();
                Search.Focus();
            };
            SizeChanged += (sender, args) => Arrange(args.NewSize.Width);
            Loaded += (sender, args) => Restore();
        }

        private SurahLibrary Surahs => app.Recitations.Surahs;

        /// <summary>Where the back button leads.</summary>
        private FrameworkElement Before => view == oneReciter ? ReciterView : view == ReciterView && surah != null ? SurahView : (FrameworkElement)Sections;

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            if (e.Key != Key.Escape || view == Sections) return;
            GoBack();
            e.Handled = true;
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.ChangedButton == MouseButton.XButton1) GoBack();
        }

        private void GoBack() => Open(Before, true);

        private void Open(FrameworkElement next, bool back = false)
        {
            if (next == view) return;
            if (next == SurahView && SurahList.Children.Count == 0) FillSurahs();

            FrameworkElement old = view;
            view = next;
            old.IsHitTestVisible = false;
            Zoom(old, 1, back ? 1.02 : 0.97, 1, 0, Motion.Quick, () =>
            {
                if (view != old) old.Visibility = Visibility.Collapsed;
            });
            next.Visibility = Visibility.Visible;
            next.IsHitTestVisible = true;
            Zoom(next, back ? 1.02 : 0.97, 1, 0, 1, Motion.Normal, null);
            if (next == SurahView) Search.Focus();
            else if (next == RecitationView) RecitationView.Open();
            else if (next != oneReciter) next.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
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

        /// <summary>Puts the surah that was heard last back in the player. The hand-picked list does it for its own.</summary>
        private async void Restore()
        {
            if (app.Player.Current != null || !(Surahs.Find(app.Recitations.Settings.Last) is SurahRecitation last)) return;
            app.Player.Restore(Surahs.By(last.By));
            await Surahs.Load(last.By); // for its length
        }

        private async void FillSurahs()
        {
            foreach (Surah item in Quran.Surahs)
            {
                var row = new Button { DataContext = item, Style = (Style)FindResource("SurahRow"), Visibility = Fits(item) ? Visibility.Visible : Visibility.Collapsed };
                row.Click += (sender, args) => ChooseReciter(item);
                SurahList.Children.Add(row);
                // The rows below the window come a few at a time, so it opens at once.
                if (item.Number >= FirstRows && item.Number % 6 == 0) await Dispatcher.Yield(DispatcherPriority.Background);
            }
        }

        /// <summary>With a surah it plays at once, and without one the surahs of the reciter come next.</summary>
        private void ChooseReciter(Surah chosen)
        {
            bool first = ReciterList.Children.Count == 0;
            surah = chosen;
            ReciterTitle.Text = chosen == null ? Texts.Say("Sipas recituesit", "By reciter") : chosen.Name;
            ReciterNote.Text = chosen == null ? "" : Texts.Say("Zgjidh recituesin", "Choose a reciter");
            for (int i = 0; i < Quran.Reciters.Length; i++)
            {
                if (first) ReciterList.Children.Add(MakeCard(i));
                ((FrameworkElement)ReciterList.Children[i]).DataContext = new Choice(Quran.Reciters[i], chosen == null ? null : Surahs.By(Quran.Reciters[i])[chosen.Number - 1]);
            }
            ReciterScroll.ScrollToTop();
            Open(ReciterView);
            if (chosen != null) LoadLengths();
        }

        private Button MakeCard(int index)
        {
            var card = new Button { Tag = index + 2, Style = (Style)FindResource("ReciterCard") };
            card.Click += (sender, args) =>
            {
                var choice = (Choice)card.DataContext;
                if (choice.Recitation == null)
                {
                    oneReciter.Open(choice.Reciter);
                    Open(oneReciter);
                    return;
                }
                if (app.Player.Current != choice.Recitation) app.Player.Play(Surahs.By(choice.Reciter), choice.Recitation);
                else if (!app.Player.Playing) app.Player.Toggle();
                (Window.GetWindow(this) as MainWindow)?.OpenPlayer();
            };
            card.Enter(delay: index * 30);
            return card;
        }

        /// <summary>One reciter after the other, because it is only to know how long each one takes.</summary>
        private async void LoadLengths()
        {
            Surah asked = surah;
            foreach (Reciter reciter in Quran.Reciters)
            {
                if (surah != asked || !await Surahs.Load(reciter)) return;
            }
        }

        private bool Fits(Surah item)
        {
            string typed = Search.Text.Trim();
            string wanted = Quran.Plain(typed);
            return typed.Length == 0
                || item.Number.ToString() == typed
                || (wanted.Length > 0 && Quran.Plain($"Surah {item.English} {item.Albanian}").Contains(wanted))
                || item.Arabic.Contains(typed);
        }

        private void Filter()
        {
            foreach (FrameworkElement row in SurahList.Children) row.Visibility = Fits((Surah)row.DataContext) ? Visibility.Visible : Visibility.Collapsed;
            SearchHint.Visibility = Search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            SearchClear.Visibility = Search.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            NoSurah.Visibility = Quran.Surahs.Any(Fits) ? Visibility.Collapsed : Visibility.Visible;
            NoSurah.Text = Texts.Say($"Nuk ka sure me emrin „{Search.Text.Trim()}“.", $"There is no surah called “{Search.Text.Trim()}”.");
            SurahScroll.ScrollToTop();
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
            SurahHead.Width = ReciterHead.Width = Math.Min(Sizes.PageWidth, Math.Max(0, width - 40));
            SearchBox.Width = width < 620 ? Math.Max(200, width - 40) : 300;
        }

        /// <summary>A card with a reciter, and what he would recite when the surah is chosen already.</summary>
        private sealed class Choice
        {
            public Choice(Reciter reciter, SurahRecitation recitation)
            {
                Reciter = reciter;
                Recitation = recitation;
            }

            public Reciter Reciter { get; }
            public SurahRecitation Recitation { get; }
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
