using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    /// <summary>The bar under every page while there is something to listen to.</summary>
    public partial class MiniPlayer : UserControl
    {
        private readonly AudioPlayer player = ((App)Application.Current).Player;
        private readonly DispatcherTimer clock = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };

        public MiniPlayer()
        {
            InitializeComponent();
            Open.Click += (sender, args) => Opened?.Invoke();
            Play.Click += (sender, args) => player.Toggle();
            Next.Click += (sender, args) => player.Next();
            Previous.Click += (sender, args) => player.Previous();
            Stop.Click += (sender, args) => player.Stop();
            clock.Tick += (sender, args) => ShowTime();
            SizeChanged += (sender, args) =>
            {
                Time.Visibility = args.NewSize.Width < 620 ? Visibility.Collapsed : Visibility.Visible;
                Previous.Visibility = args.NewSize.Width < 500 ? Visibility.Collapsed : Visibility.Visible;
                ShowTime();
            };
            IsVisibleChanged += (sender, args) => clock.IsEnabled = IsVisible;
        }

        /// <summary>The user wants the big player.</summary>
        public event Action Opened;

        internal void Refresh()
        {
            DataContext = player.Current;
            PlayIcon.Data = (Geometry)FindResource(player.Playing ? "IconPause" : "IconPlay");
            PlayIcon.Margin = new Thickness(player.Playing ? 0 : 2, 0, 0, 0);
            AutomationProperties.SetName(Play, player.Playing ? Texts.Say("Pauzë", "Pause") : Texts.Say("Luaj", "Play"));
            PlayBusy.ShowLate(player.Loading);
            ShowTime();
        }

        private void ShowTime()
        {
            if (player.Current == null) return;
            TimeSpan position = player.Position;
            Time.Text = player.Failed ? Texts.Say("Nuk ka internet", "No internet") : player.Current.Length == TimeSpan.Zero ? Recitation.Clock(position) : $"{Recitation.Clock(position)} / {player.Current.LengthText}";
            double share = position.TotalSeconds / Math.Max(1, player.Current.Length.TotalSeconds);
            Done.Width = Math.Max(0, ((FrameworkElement)Done.Parent).ActualWidth * Math.Min(1, share));
        }
    }
}
