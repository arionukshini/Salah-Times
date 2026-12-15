using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using SalahTimes.Controls;
using SalahTimes.Core;
using Windows.Storage;
using Windows.Storage.Pickers;

namespace SalahTimes.Pages
{
    /// <summary>The user's own recordings: sorted, searched and played from here.</summary>
    public partial class RecitationsView : UserControl
    {
        private const int FirstRows = 20;

        private readonly App app = (App)Application.Current;
        private readonly Dictionary<Recitation, Button> rows = new Dictionary<Recitation, Button>();
        private Recitation[] items = new Recitation[0];
        private Recitation[] shown = new Recitation[0];
        private int fills;
        private bool opened;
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
            ShuffleAll.Click += (sender, args) =>
            {
                if (shown.Length == 0) return;
                app.Player.PlayShuffled(shown);
                OpenPlayer();
            };
            ChooseFolder.Click += (sender, args) => PickFolder();
            FirstFolder.Click += (sender, args) => PickFolder();
            SizeChanged += (sender, args) => Fit(args.NewSize.Width);
        }

        /// <summary>Back to the sections.</summary>
        public event Action Closed;

        private RecitationSettings Settings => app.Recitations.Settings;

        /// <summary>Called each time the section is opened. Reads the folder the first time.</summary>
        public async void Open()
        {
            Search.Focus();
            if (opened) return;
            opened = true;
            await Load();
        }

        private async Task Load()
        {
            items = await app.Recitations.Items;
            rows.Clear();
            foreach (Recitation item in items) rows.Add(item, MakeRow(item));
            app.Player.Restore(Recitations.Sorted(items, Settings.Sort, Settings.Reversed));
            Arrange(true);
            bool empty = items.Length == 0;
            NoFolder.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
            Tools.Visibility = SearchBox.Visibility = ChooseFolder.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
            if (!empty)
            {
                Recitation[] inOrder = shown;
                await Task.Run(() =>
                {
                    foreach (Recitation item in inOrder) item.LoadThumb();
                });
                return;
            }
            bool chosen = !string.IsNullOrEmpty(Settings.Folder);
            NoFolderTitle.Text = !chosen ? Texts.Say("Zgjidh dosjen me recitimet", "Choose the folder with the recitations")
                : app.Recitations.FolderFound ? Texts.Say("Nuk ka recitime në këtë dosje", "There are no recitations in this folder")
                : Texts.Say("Dosja nuk u gjet", "The folder was not found");
            NoFolderText.Text = chosen ? Settings.Folder : Texts.Say(
                "Skedarët MP3 lexohen nga kompjuteri yt, bashkë me emrin, recituesin dhe kopertinën.",
                "The MP3 files are read from your computer, with their name, reciter and cover.");
        }

        private Button MakeRow(Recitation item)
        {
            var row = new Button { DataContext = item, Style = (Style)FindResource("RecitationRow"), Tag = narrow ? "Narrow" : null };
            row.Click += (sender, args) =>
            {
                if ((args.OriginalSource as FrameworkElement)?.Tag as string == "Heart")
                {
                    app.Recitations.SetFavorite(item, !item.Favorite);
                    if (OnlyFavorites.IsChecked == true) Arrange(false);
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
            string wanted = Quran.Plain(typed);
            bool onlyFavorites = OnlyFavorites.IsChecked == true;
            bool isNumber = int.TryParse(typed, out int number);
            shown = Recitations.Sorted(items, Settings.Sort, Settings.Reversed)
                .Where(item => !onlyFavorites || item.Favorite)
                .Where(item => typed.Length == 0
                    || (isNumber ? item.Surah?.Number == number : wanted.Length > 0 && item.SearchText.Contains(wanted))
                    || item.Arabic.Contains(typed))
                .ToArray();

            SearchHint.Visibility = Search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            SearchClear.Visibility = Search.Text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            ReverseIcon.Data = (Geometry)FindResource(Settings.Reversed ? "IconSortDown" : "IconSortUp");
            Total.Text = Summary(shown);
            ShuffleAll.IsEnabled = shown.Length > 0;
            Nothing.Visibility = shown.Length > 0 || items.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            Nothing.Text = typed.Length > 0
                ? Texts.Say($"Nuk ka recitim për „{typed}“.", $"There is no recitation for “{typed}”.")
                : Texts.Say("Ende nuk ke të preferuara. Shtoji me zemrën te recitimi.", "No favorites yet. Add them with the heart on a recitation.");

            Fill(animate);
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
                var grid = new TileGrid { MinTile = 400, Gap = 10, Columns = narrow ? 1 : 0 };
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

        private async void PickFolder()
        {
            var picker = new FolderPicker { SuggestedStartLocation = PickerLocationId.MusicLibrary };
            picker.FileTypeFilter.Add("*");
            ((IInitializeWithWindow)(object)picker).Initialize(new WindowInteropHelper(Window.GetWindow(this)).Handle);
            StorageFolder folder = await picker.PickSingleFolderAsync();
            if (folder == null || folder.Path == Settings.Folder) return;
            app.Player.Stop();
            Settings.Folder = folder.Path;
            Settings.Save();
            app.Recitations.Forget();
            await Load();
        }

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
            SearchBox.Width = width < 620 ? Math.Max(200, Math.Min(340, width - 94)) : 300;
            bool tiny = width < 480;
            Sorts.Compact = tiny;
            ShuffleText.Visibility = Total.Visibility = tiny ? Visibility.Collapsed : Visibility.Visible;
            ShuffleAll.Padding = new Thickness(tiny ? 13 : 18, 0, tiny ? 13 : 18, 0);
        }

        /// <summary>Tells a Windows dialog which window it belongs to.</summary>
        [ComImport, Guid("3E68D4BD-7135-4D10-8018-9FB6D9F33FA1"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IInitializeWithWindow
        {
            void Initialize(IntPtr window);
        }
    }
}
