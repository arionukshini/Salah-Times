using System;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using SalahTimes.Controls;
using SalahTimes.Core;
using SalahTimes.Pages;

namespace SalahTimes
{
    /// <summary>A page that shows times and has to follow the clock and the city.</summary>
    internal interface IClockPage
    {
        void Update(DateTime now, City city);
    }

    public partial class MainWindow : Window
    {
        // Their places in the menu.
        private const int Quran = 3;
        private const int Dua = 4;
        private const int Settings = 5;

        private readonly AppSettings settings;
        private readonly FrameworkElement[] pages = new FrameworkElement[6];
        private readonly DispatcherTimer clock = new DispatcherTimer(DispatcherPriority.Normal);
        private readonly AudioPlayer player = ((App)Application.Current).Player;
        private readonly ScaleTransform zoom = new ScaleTransform();
        private int current = -1;
        private bool leaving; // the last page is on its way out
        private MiniPlayer miniPlayer;
        private PlayerPage playerPage;
        private IInputElement focusBefore; // the player was opened
        private bool playerOpen;

        public MainWindow(AppSettings settings)
        {
            this.settings = settings;
            InitializeComponent();
            RestoreSize();

            foreach (string icon in new[] { "IconHome", "IconExtra", "IconHeadphones", "IconQuran", "IconDua", "IconSettings" }) Tabs.Add("", (Geometry)FindResource(icon));
            NameTabs();
            Tabs.Selected += Open;

            Cities.ItemsSource = PrayerTimes.Cities;
            Cities.SelectedItem = settings.City;
            Cities.SelectionChanged += (sender, args) => SetCity((City)Cities.SelectedItem);

            Root.LayoutTransform = zoom;
            Frame.SizeChanged += (sender, args) => Fit(args.NewSize);
            SourceInitialized += (sender, args) => Native.StyleTitleBar(new WindowInteropHelper(this).Handle);
            Loaded += (sender, args) => Tabs.Select(0);
            clock.Tick += (sender, args) => Tick();
            Activated += (sender, args) => AskOthers();
            StateChanged += (sender, args) =>
            {
                Tick();
                Settle();
            };
            player.Changed += ShowMiniPlayer;
            ShowMiniPlayer();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);
            settings.WindowMaximized = WindowState == WindowState.Maximized;
            settings.WindowWidth = RestoreBounds.Width;
            settings.WindowHeight = RestoreBounds.Height;
        }

        protected override void OnClosed(EventArgs e)
        {
            clock.Stop();
            player.Changed -= ShowMiniPlayer;
            base.OnClosed(e);
        }

        internal void SetCity(City city)
        {
            if (city == settings.City) return;
            settings.City = city;
            Cities.SelectedItem = city;
            (pages[Settings] as SettingsPage)?.ShowCity();
            ((App)Application.Current).SettingsChanged();
            UpdatePage();
        }

        /// <summary>Another language was chosen in the settings, which follow on their own.</summary>
        internal void Translate()
        {
            NameTabs();
            // The rest is made again when it is opened.
            for (int i = 0; i < pages.Length; i++)
            {
                if (i != current) pages[i] = null;
            }
            Root.Children.Remove(playerPage);
            playerPage = null;
        }

        private void NameTabs() => Tabs.Rename(
            Texts.Say("Ballina", "Home"), "Extra", Texts.Say("Recitimet", "Recitations"), Texts.Say("Kurani", "Quran"), "Dua", Texts.Say("Cilësimet", "Settings"));

        /// <summary>The big player, over everything else in the window.</summary>
        internal void OpenPlayer()
        {
            if (playerOpen || player.Current == null) return;
            playerOpen = true;
            focusBefore = Keyboard.FocusedElement;
            if (playerPage == null)
            {
                playerPage = new PlayerPage();
                playerPage.Closed += ClosePlayer;
                playerPage.Colored += ColorTitleBar;
                Grid.SetRowSpan(playerPage, 3);
            }
            if (!Root.Children.Contains(playerPage)) Root.Children.Add(playerPage);
            playerPage.IsHitTestVisible = true;
            playerPage.Enter(y: 70, ms: Motion.Slow);
            playerPage.Play.Focus();
            ColorTitleBar();
        }

        private void ColorTitleBar()
        {
            IntPtr window = new WindowInteropHelper(this).Handle;
            if (playerOpen) Native.ColorTitleBar(window, playerPage.TopColor);
            else Native.StyleTitleBar(window);
        }

        private void ClosePlayer()
        {
            if (!playerOpen) return;
            playerOpen = false;
            playerPage.IsHitTestVisible = false;
            ColorTitleBar();
            var move = new TranslateTransform();
            playerPage.RenderTransform = move;
            move.Animate(TranslateTransform.YProperty, 70);
            playerPage.Animate(OpacityProperty, 0, done: () =>
            {
                if (!playerOpen) Root.Children.Remove(playerPage);
            });
            focusBefore?.Focus();
        }

        private void ShowMiniPlayer()
        {
            if (player.Current == null)
            {
                if (miniPlayer != null) miniPlayer.Visibility = Visibility.Collapsed;
                return;
            }
            if (miniPlayer == null)
            {
                miniPlayer = new MiniPlayer();
                miniPlayer.Opened += OpenPlayer;
                Grid.SetRow(miniPlayer, 2);
                // Under the big player, which may be open already.
                Root.Children.Insert(Root.Children.IndexOf(Pages) + 1, miniPlayer);
            }
            if (miniPlayer.Visibility != Visibility.Visible || !miniPlayer.IsLoaded) miniPlayer.Enter(y: 60);
            miniPlayer.Visibility = Visibility.Visible;
            miniPlayer.Refresh();
        }

        /// <summary>The Quran and the duas may have been read on the phone in the meantime.</summary>
        private void AskOthers()
        {
            if (current == Quran || current == Dua) DeviceSync.Current.Refresh();
        }

        /// <summary>One page goes, and then the next one comes. The two are never seen through each other.</summary>
        private void Open(int index)
        {
            if (index == current) return;
            int direction = index > current ? 1 : -1;
            FrameworkElement old = current < 0 ? null : pages[current];
            current = index;
            AskOthers();
            if (old == null)
            {
                ShowPage(0);
                return;
            }
            // Another one was chosen before the last one was gone. It takes the place of that choice.
            if (leaving) return;
            leaving = true;
            old.IsHitTestVisible = false;
            old.Leave(-24 * direction, () =>
            {
                leaving = false;
                Pages.Children.Remove(old);
                ShowPage(direction);
            });
        }

        private void ShowPage(int direction)
        {
            FrameworkElement page = pages[current] ?? (pages[current] = CreatePage(current));
            Pages.Children.Add(page);
            page.IsHitTestVisible = true;
            page.Enter(24 * direction, 0, ms: Motion.Normal);
            Tick();
        }

        private FrameworkElement CreatePage(int index)
        {
            switch (index)
            {
                case 0: return new HomePage();
                case 1: return new ExtraPage();
                case 2: return new RecitationsPage();
                case Quran: return new QuranPage();
                case Dua: return new DuaPage();
                default: return new SettingsPage(settings, SetCity);
            }
        }

        /// <summary>Runs right as each second changes, and rests while the window is minimized.</summary>
        private void Tick()
        {
            clock.Stop();
            if (WindowState == WindowState.Minimized) return;
            UpdatePage();
            clock.Interval = TimeSpan.FromMilliseconds(1005 - DateTime.UtcNow.Millisecond);
            clock.Start();
        }

        private void UpdatePage()
        {
            if (current >= 0) (pages[current] as IClockPage)?.Update(DateTime.UtcNow, settings.City);
        }

        private void Fit(Size window)
        {
            zoom.ScaleX = zoom.ScaleY = Sizes.Zoom(window);
            ArrangeBar(window.Width / zoom.ScaleX);
        }

        /// <summary>The window jumps to its new size at once, so what is in it comes in softly.</summary>
        private void Settle()
        {
            if (WindowState == WindowState.Minimized || !IsLoaded) return;
            Root.Animate(OpacityProperty, 1, Motion.Slow, 0);
        }

        private void ArrangeBar(double width)
        {
            bool small = width < 700;
            Tabs.Compact = width < 1010;
            Tabs.PillPadding = width < 540 ? 11 : 16;
            Cities.Compact = small;
            Brand.Visibility = small ? Visibility.Collapsed : Visibility.Visible;
            BrandName.Visibility = width < 1050 ? Visibility.Collapsed : Visibility.Visible;
            Tabs.HorizontalAlignment = small ? HorizontalAlignment.Left : HorizontalAlignment.Center;
            Bar.Margin = small ? new Thickness(14, 10, 14, 10) : new Thickness(20, 14, 20, 14);
        }

        private void RestoreSize()
        {
            Rect screen = SystemParameters.WorkArea;
            Width = Math.Min(screen.Width, settings.WindowWidth > 0 ? settings.WindowWidth : 1060);
            Height = Math.Min(screen.Height, settings.WindowHeight > 0 ? settings.WindowHeight : 760);
            if (settings.WindowMaximized) WindowState = WindowState.Maximized;
        }
    }
}
