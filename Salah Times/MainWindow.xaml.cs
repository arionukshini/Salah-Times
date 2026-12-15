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
        private readonly AppSettings settings;
        private readonly FrameworkElement[] pages = new FrameworkElement[4];
        private readonly DispatcherTimer clock = new DispatcherTimer(DispatcherPriority.Normal);
        private readonly AudioPlayer player = ((App)Application.Current).Player;
        private int current = -1;
        private MiniPlayer miniPlayer;
        private PlayerPage playerPage;
        private IInputElement focusBefore; // the player was opened
        private bool playerOpen;

        public MainWindow(AppSettings settings)
        {
            this.settings = settings;
            InitializeComponent();
            RestoreSize();

            foreach (string icon in new[] { "IconHome", "IconExtra", "IconQuran", "IconSettings" }) Tabs.Add("", (Geometry)FindResource(icon));
            NameTabs();
            Tabs.Selected += Open;

            Cities.ItemsSource = PrayerTimes.Cities;
            Cities.SelectedItem = settings.City;
            Cities.SelectionChanged += (sender, args) => SetCity((City)Cities.SelectedItem);

            SizeChanged += (sender, args) => ArrangeBar();
            SourceInitialized += (sender, args) => Native.StyleTitleBar(new WindowInteropHelper(this).Handle);
            Loaded += (sender, args) => Tabs.Select(0);
            clock.Tick += (sender, args) => Tick();
            StateChanged += (sender, args) => Tick();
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
            (pages[3] as SettingsPage)?.ShowCity();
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
            Texts.Say("Ballina", "Home"), "Extra", Texts.Say("Kurani", "Quran"), Texts.Say("Cilësimet", "Settings"));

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

        private void Open(int index)
        {
            if (index == current) return;
            FrameworkElement old = current < 0 ? null : pages[current];
            int direction = index > current ? 1 : -1;
            bool first = current < 0;
            current = index;

            FrameworkElement page = pages[index] ?? (pages[index] = CreatePage(index));
            old?.Leave(-36 * direction, () =>
            {
                // Unless it was opened again before it was gone.
                if (pages[current] != old) Pages.Children.Remove(old);
            });
            if (old != null) old.IsHitTestVisible = false;
            if (!Pages.Children.Contains(page)) Pages.Children.Add(page);
            page.IsHitTestVisible = true;
            page.Enter(first ? 0 : 36 * direction, 0, ms: Motion.Slow);
            Tick();
        }

        private FrameworkElement CreatePage(int index)
        {
            switch (index)
            {
                case 0: return new HomePage();
                case 1: return new ExtraPage();
                case 2: return new QuranPage();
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

        private void ArrangeBar()
        {
            bool small = ActualWidth < 660;
            Tabs.Compact = ActualWidth < 800;
            Cities.Compact = small;
            Brand.Visibility = small ? Visibility.Collapsed : Visibility.Visible;
            BrandName.Visibility = ActualWidth < 980 ? Visibility.Collapsed : Visibility.Visible;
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
