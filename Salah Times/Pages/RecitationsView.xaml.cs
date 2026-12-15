using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    /// <summary>The hand-picked recordings: sorted, searched, played and downloaded from here.</summary>
    public partial class RecitationsView : UserControl
    {
        private const int FirstRows = 14;

        private readonly App app = (App)Application.Current;
        private readonly Dictionary<Recitation, Button> rows = new Dictionary<Recitation, Button>();
        private Recitation[] items = new Recitation[0];
        private Recitation[] shown = new Recitation[0];
        private int fills;
        private bool opened;
        private bool offline; // some covers are missing
        private bool narrow;

        public RecitationsView()
        {
            InitializeComponent();
            Sorts.Add(Texts.Say("Surja", "Surah"), (Geometry)FindResource("IconQuran"), Texts.Say("Rendit sipas sures", "Sort by surah"));
            Sorts.Add(Texts.Say("Recituesi", "Reciter"), (Geometry)FindResource("IconReciter"), Texts.Say("Rendit sipas recituesit", "Sort by reciter"));
            Sorts.Add(Texts.Say("Kohëzgjatja", "Length"), (Geometry)FindResource("IconClock"), Texts.Say("Rendit sipas kohëzgjatjes", "Sort by length"));
            Sorts.Select((int)Settings.Sort);
            Sorts.Selected += index =>
            {
                Settings.Sort = (RecitationSort)index;
                Settings.Reversed = false;
                SortChanged();
            };
            Reverse.Click += (sender, args) =>
            {
                Settings.Reversed = !Settings.Reversed;
                SortChanged();
            };

            Back.Click += (sender, args) => Closed?.Invoke();
            Search.TextChanged += (sender, args) => Arrange(false);
            Search.GotKeyboardFocus += (sender, args) => SearchEdge.BorderBrush = Palette.Accent.Brush();
            Search.LostKeyboardFocus += (sender, args) => SearchEdge.BorderBrush = Palette.Line.Brush();
            SearchClear.Click += (sender, args) =>
            {
                Search.Clear();
                Search.Focus();
            };
            OnlyFavorites.Click += (sender, args) => Arrange(true);
            OnlySaved.Click += (sender, args) => Arrange(true);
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

        /// <summary>Back to the sections.</summary>
        public event Action Closed;

        private RecitationSettings Settings => app.Recitations.Settings;

        /// <summary>Called each time the section is opened.</summary>
        public void Open()
        {
            Search.Focus();
            opened = true;
            ShowList();
            app.Recitations.Open();
        }

        private void NetworkChanged(object sender, EventArgs args) => Dispatcher.BeginInvoke(new Action(() =>
        {
            if (!opened) return;
            if (items.Length == 0) app.Recitations.Open();
            else if (offline) LoadThumbs();
        }));

        private void ShowList()
        {
            bool empty = app.Recitations.Items.Length == 0;
            bool loading = app.Recitations.Loading;
            Empty.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            Tools.Visibility = SearchBox.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
            EmptyTitle.Text = loading ? Texts.Say("Po ngarkohen recitimet", "Loading the recitations") : Texts.Say("Nuk ka internet", "There is no internet");
            EmptyBusy.Visibility = loading ? Visibility.Visible : Visibility.Collapsed;
            EmptyOffline.Visibility = EmptyHelp.Visibility = loading ? Visibility.Collapsed : Visibility.Visible;
            if (empty || items == app.Recitations.Items) return;

            bool first = items.Length == 0;
            items = app.Recitations.Items;
            foreach (Recitation item in items.Where(item => !rows.ContainsKey(item))) rows.Add(item, MakeRow(item));
            app.Player.Restore(Recitations.Sorted(items, Settings.Sort, Settings.Reversed));
            Arrange(first);
            ShowDownloads();
            LoadThumbs();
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
            if (OnlySaved.IsChecked == true && !shown.SequenceEqual(Wanted())) Arrange(false);
            Downloads downloads = app.Downloads;
            bool busy = downloads.Left > 0;
            Recitation[] missing = shown.Where(item => item.Download == DownloadState.None).ToArray();
            string size = Downloads.Size(missing.Sum(item => item.Bytes));
            DownloadAll.Visibility = busy || missing.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
            DownloadIcon.Data = (Geometry)FindResource(busy ? "IconClose" : "IconDownload");
            DownloadText.Text = busy ? downloads.Left + Texts.Say(" mbeten", " left") : size;
            string name = busy ? Texts.Say("Ndalo shkarkimet", "Stop the downloads") : Texts.Say("Shkarko krejt listën", "Download the whole list");
            System.Windows.Automation.AutomationProperties.SetName(DownloadAll, name);
            DownloadAll.ToolTip = busy ? name : $"{name}, {missing.Length} ({size})";

            Trouble.Visibility = downloads.DiskFull || (downloads.Offline && busy) ? Visibility.Visible : Visibility.Collapsed;
            TroubleIcon.Data = (Geometry)FindResource(downloads.DiskFull ? "IconWarning" : "IconOffline");
            TroubleText.Text = downloads.DiskFull
                ? Texts.Say("Nuk mund të ruhej. Shiko a ka vend të lirë në disk.", "It could not be saved. Check if there is free space on the disk.")
                : Texts.Say("Nuk ka internet. Shkarkimi vazhdon vetë sapo të kthehet lidhja.", "There is no internet. The download goes on by itself once it is back.");
        }

        private Button MakeRow(Recitation item)
        {
            var row = new Button { DataContext = item, Style = (Style)FindResource("RecitationRow"), Tag = narrow ? "Narrow" : null };
            row.Click += (sender, args) =>
            {
                switch ((args.OriginalSource as FrameworkElement)?.Tag as string)
                {
                    case "Heart":
                        app.Recitations.SetFavorite(item, !item.Favorite);
                        if (OnlyFavorites.IsChecked == true) Arrange(false);
                        return;
                    case "Download":
                        app.Downloads.Switch(item);
                        return;
                }
                if (app.Player.Current != item) app.Player.Play(shown, item);
                OpenPlayer();
            };
            return row;
        }

        private void SortChanged()
        {
            Settings.Save();
            Arrange(true);
            Scroll.ScrollToTop();
        }

        /// <summary>Puts the rows that fit the search in their order, under a title when they form groups.</summary>
        private void Arrange(bool animate)
        {
            string typed = Search.Text.Trim();
            shown = Wanted();

            SearchHint.Visibility = Search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            SearchClear.Visibility = Search.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            ReverseIcon.Data = (Geometry)FindResource(Settings.Reversed ? "IconSortDown" : "IconSortUp");
            Total.Text = Summary(shown);
            ShuffleAll.IsEnabled = shown.Length > 0;
            Nothing.Visibility = shown.Length > 0 || items.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            Nothing.Text = typed.Length > 0
                ? Texts.Say($"Nuk ka recitim për „{typed}“.", $"There is no recitation for “{typed}”.")
                : OnlySaved.IsChecked == true ? Texts.Say("Këtu ende nuk ka asgjë të shkarkuar.", "Nothing is downloaded here yet.")
                : Texts.Say("Ende nuk ke të preferuara. Shtoji me zemrën te recitimi.", "No favorites yet. Add them with the heart on a recitation.");

            Fill(animate);
            if (items.Length > 0) ShowDownloads();
        }

        /// <summary>What fits the search and the buttons, in order.</summary>
        private Recitation[] Wanted()
        {
            string typed = Search.Text.Trim();
            string wanted = Quran.Plain(typed);
            bool isNumber = int.TryParse(typed, out int number);
            return Recitations.Sorted(items, Settings.Sort, Settings.Reversed)
                .Where(item => OnlyFavorites.IsChecked != true || item.Favorite)
                .Where(item => OnlySaved.IsChecked != true || item.Download == DownloadState.Saved)
                .Where(item => typed.Length == 0
                    || (isNumber ? item.Surah?.Number == number : wanted.Length > 0 && item.SearchText.Contains(wanted))
                    || item.Arabic.Contains(typed))
                .ToArray();
        }

        /// <summary>Puts the rows on the page. Stops when it is asked to do it again in the meantime.</summary>
        private async void Fill(bool animate)
        {
            int turn = ++fills;
            foreach (TileGrid grid in Groups.Children.OfType<TileGrid>()) grid.Children.Clear();
            Groups.Children.Clear();
            if (animate) Groups.Enter();
            int made = 0;
            foreach (IGrouping<string, Recitation> group in shown.GroupBy(GroupName))
            {
                Recitation[] all = group.ToArray();
                if (group.Key.Length > 0) Groups.Children.Add(MakeTitle(group.Key, all));
                var grid = new TileGrid { MinTile = 440, Gap = 10, Columns = narrow ? 1 : 0 };
                Groups.Children.Add(grid);
                foreach (Recitation item in all)
                {
                    Button row = rows[item];
                    bool shownBefore = row.ActualHeight > 0;
                    grid.Children.Add(row);
                    if (shownBefore || ++made < FirstRows || made % 4 > 0) continue;
                    // New rows below the window come a few at a time, so it stays smooth.
                    await Dispatcher.Yield(DispatcherPriority.Background);
                    if (turn != fills) return;
                }
            }
        }

        private string GroupName(Recitation item)
        {
            if (Settings.Sort == RecitationSort.Reciter) return item.Reciter;
            if (Settings.Sort != RecitationSort.Length) return "";
            double minutes = item.Length.TotalMinutes;
            return minutes < 5 ? Texts.Say("Deri në 5 minuta", "Up to 5 minutes")
                : minutes < 20 ? Texts.Say("5 deri në 20 minuta", "5 to 20 minutes")
                : Texts.Say("Mbi 20 minuta", "Over 20 minutes");
        }

        private UIElement MakeTitle(string name, Recitation[] group)
        {
            var play = new Button
            {
                Style = (Style)FindResource("FillButton"),
                Width = 44,
                Content = new Icon { Data = (Geometry)FindResource("IconPlay"), Size = 17, Filled = true, Margin = new Thickness(2, 0, 0, 0) },
                ToolTip = Texts.Say("Luaj të gjitha", "Play all")
            };
            System.Windows.Automation.AutomationProperties.SetName(play, $"{play.ToolTip}: {name}");
            play.Click += (sender, args) =>
            {
                app.Player.Play(group, group[0]);
                OpenPlayer();
            };
            DockPanel.SetDock(play, Dock.Right);

            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            texts.Children.Add(new TextBlock { Text = name, FontSize = 20, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
            texts.Children.Add(new TextBlock { Text = Summary(group), FontSize = 14, Foreground = Palette.Faint.Brush() });
            var title = new DockPanel { Margin = new Thickness(4, Groups.Children.Count == 0 ? 0 : 26, 4, 12) };
            title.Children.Add(play);
            title.Children.Add(texts);
            return title;
        }

        private static string Summary(Recitation[] group)
        {
            var time = TimeSpan.FromSeconds(group.Sum(item => item.Length.TotalSeconds));
            string count = group.Length == 1 ? Texts.Say("1 recitim", "1 recitation") : group.Length + Texts.Say(" recitime", " recitations");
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
                foreach (TileGrid grid in Groups.Children.OfType<TileGrid>()) grid.Columns = narrow ? 1 : 0;
                foreach (Button row in rows.Values) row.Tag = narrow ? "Narrow" : null;
            }
            Head.Width = Math.Min(1180, Math.Max(0, width - 40));
            SearchBox.Width = width < 620 ? Math.Max(200, Math.Min(400, width - 40)) : 300;
            bool tiny = width < 480;
            Sorts.Compact = tiny;
            ShuffleText.Visibility = tiny ? Visibility.Collapsed : Visibility.Visible;
            Total.Visibility = width < 620 ? Visibility.Collapsed : Visibility.Visible;
            ShuffleAll.Padding = DownloadAll.Padding = new Thickness(tiny ? 13 : 18, 0, tiny ? 13 : 18, 0);
        }
    }
}
