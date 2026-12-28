using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    /// <summary>
    /// A list of recordings, which are sorted, searched, played and downloaded from here: the hand-picked ones,
    /// or all surahs by one reciter.
    /// </summary>
    public partial class RecitationsView : UserControl
    {
        private const int FirstRows = 14;

        private readonly App app = (App)Application.Current;
        private readonly bool picked; // and not the surahs by one reciter
        private readonly RecitationSort[] sorts;
        private readonly List<Group> groups = new List<Group>();
        private Dictionary<Recitation, Button> rows = new Dictionary<Recitation, Button>();
        private Reciter reciter;
        private Recitation[] items = new Recitation[0];
        private Recitation[] shown = new Recitation[0];
        private RecitationSort sort;
        private bool reversed;
        private int fills;
        private bool opened;
        private bool offline; // some covers are missing
        private bool narrow;

        public RecitationsView() : this(true) { }

        internal RecitationsView(bool picked)
        {
            this.picked = picked;
            InitializeComponent();
            sorts = picked
                ? new[] { RecitationSort.Surah, RecitationSort.Reciter, RecitationSort.Length }
                : new[] { RecitationSort.Surah, RecitationSort.Length };
            foreach (RecitationSort kind in sorts) AddSort(kind);
            if (picked)
            {
                sort = Settings.Sort;
                reversed = Settings.Reversed;
            }
            else
            {
                SearchHint.Text = Texts.Say("Kërko suren", "Search for a surah");
                AutomationProperties.SetName(Search, SearchHint.Text);
            }
            Sorts.Select(Array.IndexOf(sorts, sort));
            Sorts.Selected += index =>
            {
                sort = sorts[index];
                reversed = false;
                SortChanged();
            };
            Reverse.Click += (sender, args) =>
            {
                reversed = !reversed;
                SortChanged();
            };

            Back.Click += (sender, args) => Closed?.Invoke();
            Search.TextChanged += (sender, args) => Filter();
            Search.GotKeyboardFocus += (sender, args) => SearchEdge.BorderBrush = Palette.Accent.Brush();
            Search.LostKeyboardFocus += (sender, args) => SearchEdge.BorderBrush = Palette.Line.Brush();
            SearchClear.Click += (sender, args) =>
            {
                Search.Clear();
                Search.Focus();
            };
            OnlyFavorites.Click += (sender, args) => FilterChanged();
            OnlySaved.Click += (sender, args) => FilterChanged();
            DownloadAll.Click += (sender, args) =>
            {
                if (app.Downloads.Left > 0) app.Downloads.CancelAll();
                else app.Downloads.Add(shown);
            };
            Retry.Click += (sender, args) => app.Recitations.Open();
            ShuffleAll.Click += (sender, args) =>
            {
                if (shown.Length == 0) return;
                app.Player.PlayShuffled(shown);
                OpenPlayer();
            };
            SizeChanged += (sender, args) => Fit(args.NewSize.Width);

            Loaded += (sender, args) =>
            {
                app.Recitations.Changed += ShowList;
                app.Downloads.Changed += ShowDownloads;
                NetworkChange.NetworkAddressChanged += NetworkChanged;
                if (opened) ShowList();
            };
            Unloaded += (sender, args) =>
            {
                app.Recitations.Changed -= ShowList;
                app.Downloads.Changed -= ShowDownloads;
                NetworkChange.NetworkAddressChanged -= NetworkChanged;
            };
        }

        /// <summary>Back to where it was opened from.</summary>
        public event Action Closed;

        private RecitationSettings Settings => app.Recitations.Settings;

        /// <summary>Called each time the hand-picked ones are opened.</summary>
        public void Open()
        {
            Search.Focus();
            opened = true;
            ShowList();
            app.Recitations.Open();
        }

        /// <summary>Shows the surahs by this reciter.</summary>
        internal void Open(Reciter chosen)
        {
            opened = true;
            if (reciter != chosen)
            {
                reciter = chosen;
                Title.Text = chosen.Name;
                Search.Clear();
                OnlyFavorites.IsChecked = OnlySaved.IsChecked = false;
                Scroll.ScrollToTop();
                ShowList();
            }
            Search.Focus();
            AskForLengths();
        }

        private async void AskForLengths()
        {
            Reciter asked = reciter;
            bool here = await app.Recitations.Surahs.Load(asked);
            if (asked != reciter) return;
            offline = !here;
            if (sort == RecitationSort.Length) Build(false);
            else Filter();
        }

        private void AddSort(RecitationSort kind)
        {
            switch (kind)
            {
                case RecitationSort.Surah:
                    Sorts.Add(Texts.Say("Surja", "Surah"), (Geometry)FindResource("IconQuran"), Texts.Say("Rendit sipas sures", "Sort by surah"));
                    break;
                case RecitationSort.Reciter:
                    Sorts.Add(Texts.Say("Recituesi", "Reciter"), (Geometry)FindResource("IconReciter"), Texts.Say("Rendit sipas recituesit", "Sort by reciter"));
                    break;
                default:
                    Sorts.Add(Texts.Say("Kohëzgjatja", "Length"), (Geometry)FindResource("IconClock"), Texts.Say("Rendit sipas kohëzgjatjes", "Sort by length"));
                    break;
            }
        }

        private void NetworkChanged(object sender, EventArgs args) => Dispatcher.BeginInvoke(new Action(() =>
        {
            if (!opened) return;
            if (!picked)
            {
                if (offline) AskForLengths();
            }
            else if (items.Length == 0) app.Recitations.Open();
            else if (offline) LoadThumbs();
        }));

        private void ShowList()
        {
            Recitation[] newest = picked ? app.Recitations.Items : reciter == null ? items : app.Recitations.Surahs.By(reciter);
            bool empty = newest.Length == 0;
            bool loading = app.Recitations.Loading;
            Empty.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            Tools.Visibility = SearchBox.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
            EmptyTitle.Text = loading ? Texts.Say("Po ngarkohen recitimet", "Loading the recitations") : Texts.Say("Nuk ka internet", "There is no internet");
            EmptyBusy.Visibility = loading ? Visibility.Visible : Visibility.Collapsed;
            EmptyOffline.Visibility = EmptyHelp.Visibility = loading ? Visibility.Collapsed : Visibility.Visible;
            if (empty || items == newest)
            {
                ShowDownloads(); // some may have been finished or deleted while this was not on the screen
                return;
            }

            bool first = items.Length == 0;
            items = newest;
            MakeRows();
            if (picked) app.Player.Restore(Recitations.Sorted(items, sort, reversed));
            Build(first);
            if (picked) LoadThumbs();
        }

        /// <summary>From the top down. The same cover is only loaded once.</summary>
        private async void LoadThumbs()
        {
            Recitation[] missing = shown.Concat(items.Except(shown)).Where(item => item.Thumb == null).ToArray();
            await Task.Run(() => Parallel.ForEach(missing.GroupBy(item => item.Cover), new ParallelOptions { MaxDegreeOfParallelism = 4 }, group =>
            {
                foreach (Recitation item in group) item.LoadThumb();
            }));
            offline = missing.Any(item => item.Thumb == null);
        }

        private void ShowDownloads()
        {
            if (items.Length == 0) return;
            if (OnlySaved.IsChecked == true && !shown.SequenceEqual(Wanted())) Filter();
            Downloads downloads = app.Downloads;
            bool busy = downloads.Left > 0;
            Recitation[] missing = shown.Where(item => item.Download == DownloadState.None).ToArray();
            long bytes = missing.Sum(item => item.Bytes);
            // Nobody says how big the surahs are before they come, so theirs is only about right.
            string size = bytes == 0 ? "" : picked ? Downloads.Size(bytes) : "≈ " + Downloads.Size(bytes);
            DownloadAll.Visibility = busy || missing.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            DownloadIcon.Data = (Geometry)FindResource(busy ? "IconClose" : "IconDownload");
            DownloadText.Text = busy ? downloads.Left + Texts.Say(" mbeten", " left") : size.Length > 0 ? size : Texts.Say("Shkarko", "Download");
            string name = busy ? Texts.Say("Ndalo shkarkimet", "Stop the downloads") : Texts.Say("Shkarko krejt listën", "Download the whole list");
            AutomationProperties.SetName(DownloadAll, name);
            DownloadAll.ToolTip = busy ? name : size.Length > 0 ? $"{name}, {missing.Length} ({size})" : $"{name}, {missing.Length}";

            Trouble.Visibility = downloads.DiskFull || (downloads.Offline && busy) ? Visibility.Visible : Visibility.Collapsed;
            TroubleIcon.Data = (Geometry)FindResource(downloads.DiskFull ? "IconWarning" : "IconOffline");
            TroubleText.Text = downloads.DiskFull
                ? Texts.Say("Nuk mund të ruhej. Shiko a ka vend të lirë në disk.", "It could not be saved. Check if there is free space on the disk.")
                : Texts.Say("Nuk ka internet. Shkarkimi vazhdon vetë sapo të kthehet lidhja.", "There is no internet. The download goes on by itself once it is back.");
        }

        /// <summary>A row for everything in the list. The ones that are there already are used again.</summary>
        private void MakeRows()
        {
            var old = rows;
            rows = new Dictionary<Recitation, Button>();
            foreach (Recitation item in items)
            {
                if (!old.TryGetValue(item, out Button row)) continue;
                rows.Add(item, row);
                old.Remove(item);
            }
            var free = new Queue<Button>(old.Values);
            foreach (Recitation item in items.Where(item => !rows.ContainsKey(item)))
            {
                Button row = free.Count > 0 ? free.Dequeue() : MakeRow();
                row.DataContext = item;
                rows.Add(item, row);
            }
        }

        private Button MakeRow()
        {
            var row = new Button { Style = (Style)FindResource("RecitationRow"), Tag = narrow ? "Narrow" : null };
            row.Click += (sender, args) =>
            {
                var item = (Recitation)row.DataContext;
                switch ((args.OriginalSource as FrameworkElement)?.Tag as string)
                {
                    case "Heart":
                        app.Recitations.SetFavorite(item, !item.Favorite);
                        if (OnlyFavorites.IsChecked == true) Filter();
                        return;
                    case "Download":
                        app.Downloads.Switch(item);
                        return;
                }
                // A surah goes on with the next one, whatever is searched for at the moment.
                if (app.Player.Current != item) app.Player.Play(picked ? shown : items, item);
                else if (!picked && !app.Player.Playing) app.Player.Toggle();
                OpenPlayer();
            };
            return row;
        }

        private void SortChanged()
        {
            if (picked)
            {
                Settings.Sort = sort;
                Settings.Reversed = reversed;
                Settings.Save();
            }
            Build(true);
            Scroll.ScrollToTop();
        }

        private void FilterChanged()
        {
            Filter();
            Scroll.ScrollToTop();
            Groups.Enter();
        }

        /// <summary>What fits the search and the buttons, in order.</summary>
        private Recitation[] Wanted()
        {
            string typed = Search.Text.Trim();
            string wanted = Quran.Plain(typed);
            bool isNumber = int.TryParse(typed, out int number);
            return Recitations.Sorted(items, sort, reversed)
                .Where(item => OnlyFavorites.IsChecked != true || item.Favorite)
                .Where(item => OnlySaved.IsChecked != true || item.Download == DownloadState.Saved)
                .Where(item => typed.Length == 0
                    || (isNumber ? item.Surah?.Number == number : wanted.Length > 0 && item.SearchText.Contains(wanted))
                    || item.Arabic.Contains(typed))
                .ToArray();
        }

        /// <summary>Only hides and shows rows, so the list keeps up with typing.</summary>
        private void Filter()
        {
            string typed = Search.Text.Trim();
            shown = Wanted();
            var visible = new HashSet<Recitation>(shown);
            foreach (KeyValuePair<Recitation, Button> row in rows) row.Value.Visibility = visible.Contains(row.Key) ? Visibility.Visible : Visibility.Collapsed;
            bool first = true;
            foreach (Group group in groups)
            {
                group.Show(group.Items.Where(visible.Contains).ToArray(), first);
                first &= group.Shown.Length == 0;
            }

            SearchHint.Visibility = Search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            SearchClear.Visibility = Search.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            ReverseIcon.Data = (Geometry)FindResource(reversed ? "IconSortDown" : "IconSortUp");
            Total.Text = Summary(shown) + (picked ? "" : Texts.Say("  ·  Audio nga Quran.com", "  ·  Audio from Quran.com"));
            ShuffleAll.IsEnabled = shown.Length > 0;
            Nothing.Visibility = shown.Length > 0 || items.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            Nothing.Text = typed.Length > 0
                ? picked ? Texts.Say($"Nuk ka recitim për „{typed}“.", $"There is no recitation for “{typed}”.")
                : Texts.Say($"Nuk ka sure me emrin „{typed}“.", $"There is no surah called “{typed}”.")
                : OnlySaved.IsChecked == true ? Texts.Say("Këtu ende nuk ka asgjë të shkarkuar.", "Nothing is downloaded here yet.")
                : Texts.Say("Ende nuk ke të preferuara. Shtoji me zemrën te recitimi.", "No favorites yet. Add them with the heart on a recitation.");
            ShowDownloads();
        }

        /// <summary>
        /// Puts all rows on the page in their order, under a title when they form groups. Stops when it is asked
        /// to do it again in the meantime.
        /// </summary>
        private async void Build(bool animate)
        {
            int turn = ++fills;
            foreach (Group group in groups) group.Grid.Children.Clear();
            groups.Clear();
            Groups.Children.Clear();
            foreach (IGrouping<string, Recitation> same in Recitations.Sorted(items, sort, reversed).GroupBy(GroupName))
            {
                var group = new Group { Items = same.ToArray(), Grid = new TileGrid { MinTile = 440, Gap = 10, Columns = narrow ? 1 : 0 } };
                if (same.Key.Length > 0) Groups.Children.Add(group.Title = MakeTitle(same.Key, group));
                Groups.Children.Add(group.Grid);
                groups.Add(group);
            }
            Filter();
            if (animate) Groups.Enter();

            int made = 0;
            foreach (Group group in groups.ToArray())
            {
                foreach (Recitation item in group.Items)
                {
                    Button row = rows[item];
                    bool shownBefore = row.ActualHeight > 0;
                    group.Grid.Children.Add(row);
                    if (shownBefore || row.Visibility != Visibility.Visible || ++made < FirstRows || made % 4 > 0) continue;
                    // New rows below the window come a few at a time, so it stays smooth.
                    await Dispatcher.Yield(DispatcherPriority.Background);
                    if (turn != fills) return;
                }
            }
        }

        private string GroupName(Recitation item)
        {
            if (sort == RecitationSort.Reciter) return item.Reciter;
            if (sort != RecitationSort.Length || item.Length == TimeSpan.Zero) return "";
            double minutes = item.Length.TotalMinutes;
            return minutes < 5 ? Texts.Say("Deri në 5 minuta", "Up to 5 minutes")
                : minutes < 20 ? Texts.Say("5 deri në 20 minuta", "5 to 20 minutes")
                : Texts.Say("Mbi 20 minuta", "Over 20 minutes");
        }

        private FrameworkElement MakeTitle(string name, Group group)
        {
            var play = new Button
            {
                Style = (Style)FindResource("FillButton"),
                Width = 44,
                Content = new Icon { Data = (Geometry)FindResource("IconPlay"), Size = 17, Filled = true, Margin = new Thickness(2, 0, 0, 0) },
                ToolTip = Texts.Say("Luaj të gjitha", "Play all")
            };
            AutomationProperties.SetName(play, $"{play.ToolTip}: {name}");
            play.Click += (sender, args) =>
            {
                app.Player.Play(group.Shown, group.Shown[0]);
                OpenPlayer();
            };
            DockPanel.SetDock(play, Dock.Right);

            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            texts.Children.Add(new TextBlock { Text = name, FontSize = 20, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
            texts.Children.Add(group.Note = new TextBlock { FontSize = 14, Foreground = Palette.Faint.Brush() });
            group.Describe = Summary;
            var title = new DockPanel();
            title.Children.Add(play);
            title.Children.Add(texts);
            return title;
        }

        private string Summary(Recitation[] group)
        {
            var time = TimeSpan.FromSeconds(group.Sum(item => item.Length.TotalSeconds));
            string count = picked
                ? group.Length == 1 ? Texts.Say("1 recitim", "1 recitation") : group.Length + Texts.Say(" recitime", " recitations")
                : group.Length == 1 ? Texts.Say("1 sure", "1 surah") : group.Length + Texts.Say(" sure", " surahs");
            if (time == TimeSpan.Zero) return count;
            return time.TotalHours >= 1
                ? $"{count}, {(int)time.TotalHours} {Texts.Say("orë", "h")} {time.Minutes} min"
                : $"{count}, {Math.Max(1, Math.Round(time.TotalMinutes))} min";
        }

        private void OpenPlayer() => (Window.GetWindow(this) as MainWindow)?.OpenPlayer();

        private void Fit(double width)
        {
            bool small = width < 560;
            if (small != narrow)
            {
                narrow = small;
                foreach (Group group in groups) group.Grid.Columns = narrow ? 1 : 0;
                foreach (Button row in rows.Values) row.Tag = narrow ? "Narrow" : null;
            }
            Head.Width = Math.Min(Sizes.PageWidth, Math.Max(0, width - 40));
            SearchBox.Width = width < 620 ? Math.Max(200, Math.Min(400, width - 40)) : 300;
            bool tiny = width < 480;
            Sorts.Compact = tiny;
            ShuffleText.Visibility = tiny ? Visibility.Collapsed : Visibility.Visible;
            Total.Visibility = width < 620 ? Visibility.Collapsed : Visibility.Visible;
            ShuffleAll.Padding = DownloadAll.Padding = new Thickness(tiny ? 13 : 18, 0, tiny ? 13 : 18, 0);
        }

        /// <summary>Rows that belong together. The title is missing when there is only one group.</summary>
        private sealed class Group
        {
            public Recitation[] Items;
            public TileGrid Grid;
            public FrameworkElement Title;
            public TextBlock Note;
            public Func<Recitation[], string> Describe;

            public Recitation[] Shown { get; private set; }

            public void Show(Recitation[] shown, bool first)
            {
                Shown = shown;
                if (Title == null) return;
                Title.Visibility = shown.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
                Title.Margin = new Thickness(4, first ? 0 : 26, 4, 12);
                Note.Text = Describe(shown);
            }
        }
    }
}
