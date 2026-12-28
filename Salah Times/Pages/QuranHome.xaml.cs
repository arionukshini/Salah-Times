using System;
using System.Collections.Generic;
using System.ComponentModel;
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
    /// <summary>The first page of the Quran: the goal, the days, the numbers, and everything there is to read.</summary>
    public partial class QuranHome : UserControl
    {
        private readonly ReaderSettings settings = ReaderSettings.Current;
        private readonly ReadingLog log = ReadingLog.Current;
        private readonly List<DayMark> marks = new List<DayMark>();
        private readonly NumberTile hasanat = new NumberTile("IconHeart", Color.FromRgb(0xFF, 0x6B, 0x9D), Texts.Say("Hasanate", "Hasanat"), true);
        private readonly NumberTile verses = new NumberTile("IconReading", Color.FromRgb(0x5A, 0xA9, 0xFF), Texts.Say("Ajete", "Verses"));
        private readonly NumberTile time = new NumberTile("IconClock", Color.FromRgb(0xFF, 0x9F, 0x5A), Texts.Say("Koha", "Time"));
        private readonly NumberTile pages = new NumberTile("IconQuran", Color.FromRgb(0x3D, 0xDC, 0x97), Texts.Say("Faqe", "Pages"));
        private int span; // today, this week or everything
        private bool filled;

        public QuranHome()
        {
            InitializeComponent();
            Read.Click += (sender, args) => Reading?.Invoke(null);
            Span.Add(Texts.Say("Sot", "Today"));
            Span.Add(Texts.Say("Java", "Week"));
            Span.Add(Texts.Say("Gjithsej", "All"));
            Span.Select(0);
            Span.Selected += index =>
            {
                span = index;
                ShowNumbers();
            };
            foreach (NumberTile tile in new[] { hasanat, verses, time, pages }) Tiles.Children.Add(tile);
            for (int i = 0; i < 7; i++)
            {
                marks.Add(new DayMark());
                Week.Children.Add(marks[i]);
            }
            AddShortcuts();

            Kinds.Add(Texts.Say("Suret", "Surahs"), (Geometry)FindResource("IconList"));
            Kinds.Add(Texts.Say("Xhuzet", "Juzs"), (Geometry)FindResource("IconQuran"));
            Kinds.Add(Texts.Say("Të shënuarat", "Bookmarks"), (Geometry)FindResource("IconBookmark"));
            Kinds.Select(0);
            Kinds.Selected += index => ShowKind(index);
            Search.TextChanged += (sender, args) => Filter();
            Search.KeyDown += (sender, args) =>
            {
                if (args.Key == Key.Enter) OpenFound();
            };
            Search.GotKeyboardFocus += (sender, args) => SearchEdge.BorderBrush = Palette.Accent.Brush();
            Search.LostKeyboardFocus += (sender, args) => SearchEdge.BorderBrush = Palette.Line.Brush();
            SizeChanged += (sender, args) => Arrange(args.NewSize.Width);
        }

        /// <summary>To the reader, at this verse, or where it was left when it is null.</summary>
        internal event Action<Verse> Reading;

        private Panel Shown => SavedList.Visibility == Visibility.Visible ? SavedList : JuzList.Visibility == Visibility.Visible ? JuzList : (Panel)SurahList;

        /// <summary>Called each time it is opened, once the text is loaded.</summary>
        internal void Refresh()
        {
            Verse place = QuranText.Find(settings.Surah, settings.Ayah);
            ReadingDay today = log.Today;
            GoalCount.Text = $"{today.Verses}/{settings.Goal}";
            GoalBar.Share = (double)today.Verses / settings.Goal;
            GoalNote.Text = today.Verses >= settings.Goal ? Texts.Say("MashaAllah, e arrite për sot.", "MashaAllah, you reached it today.")
                : today.Verses > 0 ? Texts.Say($"Edhe {ReadingWords.Verses(settings.Goal - today.Verses)} për sot.", $"{ReadingWords.Verses(settings.Goal - today.Verses)} to go today.")
                : Texts.Say("Sot ende nuk ke lexuar.", "You have not read today yet.");
            double share = (double)place.Index / QuranText.Count;
            PlaceText.Text = $"{ReadingWords.Name(place.Surah)}  ·  {place.Ayah}/{place.Surah.Ayahs}  ·  {Texts.Say("Xhuzi", "Juz")} {place.Juz}/{QuranText.Juzs}";
            QuranShare.Text = $"{share * 100:0.0}%";
            QuranBar.Share = share;
            ReadText.Text = place.Index == 0 ? Texts.Say("Lexo Kuranin", "Read the Quran") : Texts.Say("Vazhdo leximin", "Keep reading");

            int streak = log.Streak;
            StreakText.Text = ReadingWords.Days(streak);
            StreakIcon.Filled = streak > 0;
            StreakIcon.InvalidateVisual();
            DateTime date = ReadingLog.Date, monday = Monday(date);
            for (int i = 0; i < 7; i++)
            {
                DateTime day = monday.AddDays(i);
                marks[i].Show(Texts.Say("DHMMEPS", "SMTWTFS").Substring((int)day.DayOfWeek, 1), log.WasRead(day), day == date);
            }
            ShowNumbers();
            FillLists(place);
            FillSaved();
        }

        private void ShowNumbers()
        {
            ReadingDay sum = span == 0 ? log.Today : log.Since(span == 1 ? Monday(ReadingLog.Date) : DateTime.MinValue);
            hasanat.Number = ReadingWords.Hasanat(sum.Hasanat);
            verses.Number = sum.Verses.ToString();
            time.Number = ReadingWords.Time(sum.Seconds);
            pages.Number = sum.Pages.ToString();
        }

        /// <summary>The rows below the window come a few at a time, so the page opens at once.</summary>
        private async void FillLists(Verse place)
        {
            foreach (RadioButton row in SurahList.Children)
            {
                ((SurahRow)row.DataContext).Refresh();
                row.IsChecked = ((SurahRow)row.DataContext).Surah == place.Surah;
            }
            if (filled) return;
            filled = true;
            foreach (Surah surah in Quran.Surahs)
            {
                AddRow(SurahList, new SurahRow(surah), () => settings.Surah == surah.Number ? null : QuranText.Find(surah.Number, 1), surah == place.Surah);
                if (surah.Number > 12 && surah.Number % 4 == 0) await Dispatcher.Yield(DispatcherPriority.Background);
            }
            for (int juz = 1; juz <= QuranText.Juzs; juz++)
            {
                Verse first = QuranText.StartOfJuz(juz);
                AddRow(JuzList, new PlaceRow(juz, Texts.Say("Xhuzi ", "Juz ") + juz, $"{ReadingWords.Name(first.Surah)} {first.Ayah}", first.Surah.Arabic), () => first);
                if (juz % 4 == 0) await Dispatcher.Yield(DispatcherPriority.Background);
            }
            Filter();
        }

        private void FillSaved()
        {
            SavedList.Children.Clear();
            foreach (string mark in settings.Bookmarks)
            {
                string[] parts = mark.Split(':');
                if (parts.Length != 2 || !int.TryParse(parts[0], out int surah) || !int.TryParse(parts[1], out int ayah)) continue;
                Verse verse = QuranText.Find(surah, ayah);
                AddRow(SavedList, new PlaceRow(verse.Ayah, ReadingWords.Name(verse.Surah), Texts.Say($"Ajeti {verse.Ayah}, xhuzi {verse.Juz}", $"Verse {verse.Ayah}, juz {verse.Juz}"), verse.Surah.Arabic), () => verse);
            }
            Filter();
        }

        private void AddRow(Panel list, object item, Func<Verse> verse, bool chosen = false)
        {
            var row = new RadioButton { DataContext = item, GroupName = list.Name, Style = (Style)FindResource("SurahRow"), IsChecked = chosen };
            // A click and not the choice itself, because the one that is open can be chosen again.
            row.Click += (sender, args) => Reading?.Invoke(verse());
            list.Children.Add(row);
        }

        private void ShowKind(int kind)
        {
            SurahList.Visibility = Seen(kind == 0);
            JuzList.Visibility = Seen(kind == 1);
            SavedList.Visibility = Seen(kind == 2);
            Filter();
        }

        private void Filter()
        {
            string typed = Search.Text.Trim();
            SearchHint.Visibility = Seen(Search.Text.Length == 0);
            string wanted = Quran.Plain(typed.Split(':')[0]);
            bool any = false;
            foreach (FrameworkElement row in Shown.Children)
            {
                bool match = typed.Length == 0 || ((IFindable)row.DataContext).Fits(typed, wanted);
                row.Visibility = Seen(match);
                any |= match;
            }
            Nothing.Visibility = Seen(!any && (typed.Length > 0 || Shown == SavedList));
            Nothing.Text = typed.Length > 0 ? Texts.Say("Nuk u gjet asgjë.", "Nothing was found.")
                : Texts.Say("Ende nuk ke shënuar asnjë ajet. Shtyp shenjën te ajeti që do ta gjesh përsëri.", "No bookmarks yet. Press the bookmark on a verse you want to find again.");
        }

        /// <summary>Enter opens the first one that was found, or the verse that was typed: 2:255.</summary>
        private void OpenFound()
        {
            string[] parts = Search.Text.Trim().Split(':', ' ', '.');
            if (Shown == SurahList && parts.Length == 2 && int.TryParse(parts[0], out int surah) && int.TryParse(parts[1], out int ayah) && surah >= 1 && surah <= Quran.Surahs.Length)
            {
                Search.Clear();
                Reading?.Invoke(QuranText.Find(surah, ayah));
                return;
            }
            RadioButton first = Shown.Children.OfType<RadioButton>().FirstOrDefault(row => row.Visibility == Visibility.Visible);
            if (Search.Text.Trim().Length > 0) first?.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        }

        private void AddShortcuts()
        {
            foreach ((int surah, int ayah) in new[] { (67, 1), (73, 1), (56, 1), (55, 1), (36, 1), (2, 255), (18, 1), (32, 1) })
            {
                Surah item = Quran.Surahs[surah - 1];
                string name = ayah > 1 ? Texts.Say("Ajeti Kursi", "Ayat al-Kursi") : Texts.Current.EnglishQuran ? item.English : item.Albanian;
                var button = new Button { Style = (Style)FindResource("FillButton"), Height = 40, Padding = new Thickness(17, 0, 17, 0), Margin = new Thickness(0, 0, 8, 8), Content = name };
                button.Click += (sender, args) => Reading?.Invoke(QuranText.Find(surah, ayah));
                Shortcuts.Children.Add(button);
            }
        }

        private void Arrange(double width)
        {
            bool wide = width >= 940;
            Second.Width = new GridLength(wide ? 1 : 0, GridUnitType.Star);
            Grid.SetColumn(Numbers, wide ? 1 : 0);
            Grid.SetRow(Numbers, wide ? 0 : 1);
            Numbers.Margin = wide ? new Thickness(16, 0, 0, 0) : new Thickness(0, 14, 0, 0);
            Tiles.Columns = wide || width < 640 ? 2 : 4;
            Kinds.Compact = width < 520;
        }

        private static DateTime Monday(DateTime date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

        private static Visibility Seen(bool value) => value ? Visibility.Visible : Visibility.Collapsed;

        private interface IFindable
        {
            bool Fits(string typed, string wanted);
        }

        /// <summary>A surah in the list, which also says when it can be read without internet.</summary>
        private sealed class SurahRow : INotifyPropertyChanged, IFindable
        {
            public SurahRow(Surah surah) => Surah = surah;

            public event PropertyChangedEventHandler PropertyChanged;

            public Surah Surah { get; }
            public int Number => Surah.Number;
            public string Name => Surah.Name;
            public string Note => OfflineSurahs.Current.IsSaved(Surah) ? $"{Surah.Note}  ·  {Texts.Say("e shkarkuar", "downloaded")}" : Surah.Note;
            public string Arabic => Surah.Arabic;

            public void Refresh() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Note)));

            public bool Fits(string typed, string wanted) => Surah.Number.ToString() == typed.Split(':')[0]
                || (wanted.Length > 0 && Quran.Plain($"Surah {Surah.English} {Surah.Albanian}").Contains(wanted))
                || Surah.Arabic.Contains(typed);
        }

        /// <summary>A juz or a bookmark. It looks like a surah in the list.</summary>
        private sealed class PlaceRow : IFindable
        {
            public PlaceRow(int number, string name, string note, string arabic)
            {
                Number = number;
                Name = name;
                Note = note;
                Arabic = arabic;
            }

            public int Number { get; }
            public string Name { get; }
            public string Note { get; }
            public string Arabic { get; }

            public bool Fits(string typed, string wanted) => Number.ToString() == typed || (wanted.Length > 0 && Quran.Plain(Name + Note).Contains(wanted));
        }

        /// <summary>One number with its icon and color.</summary>
        private sealed class NumberTile : Border
        {
            private readonly TextBlock number = new TextBlock { FontSize = 22, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 10, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis };

            public NumberTile(string icon, Color color, string name, bool solid = false)
            {
                CornerRadius = new CornerRadius(20);
                Padding = new Thickness(16, 14, 12, 12);
                Background = color.Alpha(0.09).Brush();
                BorderBrush = color.Alpha(0.38).Brush();
                BorderThickness = new Thickness(1);
                System.Windows.Documents.Typography.SetNumeralAlignment(number, FontNumeralAlignment.Tabular);
                var stack = new StackPanel();
                stack.Children.Add(new Icon { Data = (Geometry)Application.Current.FindResource(icon), Size = 22, Filled = solid, Foreground = color.Brush(), HorizontalAlignment = HorizontalAlignment.Left });
                stack.Children.Add(number);
                stack.Children.Add(new TextBlock { Text = name, FontSize = 14, Foreground = Palette.Muted.Brush() });
                Child = stack;
            }

            public string Number { set => number.Text = value; }
        }

        /// <summary>One day of the week: its letter in a circle, which is full when something was read.</summary>
        private sealed class DayMark : Border
        {
            private readonly TextBlock text = new TextBlock { FontSize = 13, FontWeight = FontWeights.SemiBold, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };

            public DayMark()
            {
                Width = Height = 34;
                Margin = new Thickness(3, 0, 3, 0);
                CornerRadius = new CornerRadius(17);
                BorderThickness = new Thickness(1.5);
                Child = text;
            }

            public void Show(string letter, bool read, bool today)
            {
                text.Text = letter;
                text.Foreground = (read ? Colors.White : today ? Palette.Sky : Palette.Faint).Brush();
                Background = read ? Palette.Accent.Brush() : null;
                BorderBrush = (read || today ? Palette.Accent : Palette.Line).Brush();
            }
        }
    }
}
