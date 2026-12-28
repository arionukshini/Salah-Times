using System;
using System.Globalization;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    /// <summary>The player over the whole window: the cover on the left, the controls on the right.</summary>
    public partial class PlayerPage : UserControl
    {
        private static readonly Brush On = Palette.Sky.Brush();

        private readonly App app = (App)Application.Current;
        private readonly AudioPlayer player;
        private readonly DispatcherTimer clock = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        private Recitation shown;
        private double loud; // the volume before it was muted

        public PlayerPage()
        {
            player = app.Player;
            InitializeComponent();

            Close.Click += (sender, args) => Closed?.Invoke();
            Play.Click += (sender, args) => player.Toggle();
            Next.Click += (sender, args) => player.Next();
            Previous.Click += (sender, args) => player.Previous();
            Back10.Click += (sender, args) => Skip(-10);
            Forward10.Click += (sender, args) => Skip(10);
            Shuffle.Click += (sender, args) => player.ToggleShuffle();
            Repeat.Click += (sender, args) => player.NextRepeat();
            Speed.Click += (sender, args) => player.NextSpeed();
            Sleep.Click += (sender, args) => player.NextSleep();
            Following.Click += (sender, args) => player.Next();
            Mute.Click += (sender, args) => ToggleMute();
            Heart.Click += (sender, args) => app.Recitations.SetFavorite(shown, !shown.Favorite);
            Save.Click += (sender, args) => app.Downloads.Switch(shown);
            Volume.Moved += value => player.Volume = value;
            Seek.Moved += value =>
            {
                player.Position = TimeSpan.FromSeconds(value);
                ShowTime();
            };
            Seek.Label = value => Recitation.Clock(TimeSpan.FromSeconds(value));

            clock.Tick += (sender, args) => ShowTime();
            SizeChanged += (sender, args) => Arrange(args.NewSize);
            Loaded += (sender, args) =>
            {
                player.Changed += Refresh;
                clock.Start();
                Refresh();
            };
            Unloaded += (sender, args) =>
            {
                player.Changed -= Refresh;
                clock.Stop();
            };
        }

        /// <summary>Back to the list.</summary>
        public event Action Closed;

        /// <summary>Another cover, so another color along the top.</summary>
        public event Action Colored;

        public Color TopColor { get; private set; } = Palette.Night;

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            bool onLine = Keyboard.FocusedElement is Scrubber;
            switch (e.Key)
            {
                case Key.Escape: Closed?.Invoke(); break;
                case Key.Space: player.Toggle(); break;
                case Key.Left when !onLine: Skip(-10); break;
                case Key.Right when !onLine: Skip(10); break;
                case Key.Up when !onLine: player.Volume += 0.05; break;
                case Key.Down when !onLine: player.Volume -= 0.05; break;
                case Key.M: ToggleMute(); break;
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

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.ChangedButton != MouseButton.XButton1) return;
            Closed?.Invoke();
            e.Handled = true;
        }

        private void Refresh()
        {
            if (player.Current == null)
            {
                Closed?.Invoke();
                return;
            }
            if (player.Current != shown) ShowRecitation(player.Current);

            Place.Text = player.Count > 1 ? $"{player.Place} {Texts.Say("nga", "of")} {player.Count}" : "";
            PlayIcon.Data = (Geometry)FindResource(player.Playing ? "IconPause" : "IconPlay");
            PlayIcon.Margin = new Thickness(player.Playing ? 0 : 3, 0, 0, 0);
            AutomationProperties.SetName(Play, player.Playing ? Texts.Say("Pauzë", "Pause") : Texts.Say("Luaj", "Play"));
            Problem.Visibility = player.Failed ? Visibility.Visible : Visibility.Collapsed;
            PlayBusy.ShowLate(player.Loading);

            Light(Shuffle, player.Shuffle);
            Light(Repeat, player.Repeat != RepeatMode.Off);
            RepeatIcon.Data = (Geometry)FindResource(player.Repeat == RepeatMode.One ? "IconRepeatOne" : "IconRepeat");
            AutomationProperties.SetName(Repeat, player.Repeat == RepeatMode.Off ? Texts.Say("Përsërit", "Repeat")
                : player.Repeat == RepeatMode.All ? Texts.Say("Po përsëritet lista", "Repeating the list")
                : Texts.Say("Po përsëritet ky recitim", "Repeating this recitation"));
            Light(Speed, player.Speed != 1);
            SpeedText.Text = player.Speed.ToString("0.##", CultureInfo.InvariantCulture) + "×";
            Light(Sleep, player.SleepMinutes != 0);

            if (!Volume.Pulling) Volume.Value = player.Volume;
            MuteIcon.Data = (Geometry)FindResource(player.Volume <= 0 ? "IconMuted" : player.Volume < 0.5 ? "IconVolumeLow" : "IconVolume");
            Following.DataContext = player.Following;
            Following.Visibility = player.Following == null ? Visibility.Hidden : Visibility.Visible;
            AutomationProperties.SetName(Following, Texts.Say("Më pas: ", "Up next: ") + player.Following?.FullName);
            ShowTime();
        }

        private async void ShowRecitation(Recitation item)
        {
            bool first = shown == null;
            shown = item;
            Heart.DataContext = Save.DataContext = item;
            Title.Text = item.FullName;
            Title.ToolTip = item.FullName;
            Reciter.Text = item.Credit.Length == 0 ? item.Reciter : $"{item.Reciter}  ·  {item.Credit}";
            // Without a cover the name of the reciter stands on the star pattern.
            var surah = item as SurahRecitation;
            ReciterArabic.Text = surah?.By.Arabic;
            ReciterBox.Visibility = surah != null ? Visibility.Visible : Visibility.Collapsed;
            NoCover.Visibility = surah == null ? Visibility.Visible : Visibility.Collapsed;
            Arabic.Text = item.Arabic;
            SurahNote.Text = item.Surah == null
                ? Texts.Say("Pjesë nga disa sure", "Parts of several surahs")
                : $"{Texts.Say("Surja", "Surah")} {item.Surah.Number}, {item.Surah.Note}";
            Seek.Levels = null;
            Seek.Levels = item.Levels;
            Arrange(RenderSize);

            BitmapSource glow = item.Cover == null ? Covers.StarLight : null;
            Color top = item.Cover == null ? Covers.StarTop : Palette.Night;
            BitmapSource cover = item.Cover == null ? null : await Task.Run(() =>
            {
                BitmapSource picture = Covers.Picture(item.Cover);
                if (picture != null) glow = Glow.From(picture, out top);
                return picture;
            });
            if (shown != item) return;
            Swap(OldCover, NewCover, cover, first);
            Swap(OldGlow, NewGlow, glow, first);
            TopColor = Mix(top, Palette.Night, Shade.GradientStops[0].Color.A / 255.0);
            Colored?.Invoke();
        }

        /// <summary>Fades from one picture to the next.</summary>
        private static void Swap(Image old, Image next, ImageSource source, bool first)
        {
            old.Source = next.Source;
            next.Source = source;
            next.Animate(OpacityProperty, 1, first ? Motion.Normal : 700, 0, done: () => old.Source = null);
        }

        private void ShowTime()
        {
            if (shown == null) return;
            TimeSpan position = player.Position;
            // The length of some is only known once they are open.
            bool known = shown.Length > TimeSpan.Zero;
            Seek.Maximum = Math.Max(1, known ? shown.Length.TotalSeconds : position.TotalSeconds);
            Seek.IsEnabled = known;
            if (!Seek.Pulling) Seek.Value = position.TotalSeconds;
            else position = TimeSpan.FromSeconds(Seek.Value);
            Elapsed.Text = Recitation.Clock(position);
            TimeSpan left = shown.Length - position;
            Remaining.Text = known ? "-" + Recitation.Clock(left > TimeSpan.Zero ? left : TimeSpan.Zero) : "";

            int minutes = player.SleepMinutes;
            SleepText.Text = minutes == 0 ? "" : minutes == AudioPlayer.SleepAtEnd ? Texts.Say("në fund", "at the end") : Recitation.Clock(player.SleepLeft > TimeSpan.Zero ? player.SleepLeft : TimeSpan.Zero);
            SleepText.Visibility = minutes == 0 ? Visibility.Collapsed : Visibility.Visible;
        }

        private void Skip(double seconds)
        {
            player.Skip(seconds);
            ShowTime();
        }

        private void ToggleMute()
        {
            if (player.Volume > 0)
            {
                loud = player.Volume;
                player.Volume = 0;
            }
            else player.Volume = loud > 0 ? loud : 0.8;
        }

        private static Color Mix(Color from, Color to, double amount) => Color.FromRgb(
            (byte)(from.R + (to.R - from.R) * amount),
            (byte)(from.G + (to.G - from.G) * amount),
            (byte)(from.B + (to.B - from.B) * amount));

        private static void Light(Button button, bool on)
        {
            if (on) button.Foreground = On;
            else button.ClearValue(ForegroundProperty);
        }

        /// <summary>Side by side, or one under the other when the window is narrow.</summary>
        private void Arrange(Size size)
        {
            bool wide = size.Width >= 820;
            double height = size.Height - 62; // without the top row
            double margin = wide ? Math.Min(72, size.Width * 0.05) : 24;
            double cover = wide
                ? Math.Max(240, Math.Min(Math.Min(520, size.Width * 0.4), height - 190))
                : Math.Max(150, Math.Min(Math.Min(340, size.Width - margin * 2), height - 430));

            CoverBox.Width = CoverBox.Height = cover;
            Left.Width = wide ? cover : double.NaN;
            Left.MaxWidth = wide ? double.PositiveInfinity : 460;
            Side.MaxWidth = wide ? 580 : 460;
            Body.Margin = new Thickness(margin, 8, margin, wide ? 40 : 24);
            Names.Margin = wide ? new Thickness(4, 22, 0, 0) : new Thickness(0, 16, 0, 0);

            CoverColumn.Width = wide ? GridLength.Auto : new GridLength(1, GridUnitType.Star);
            SideColumn.Width = wide ? new GridLength(1, GridUnitType.Star) : new GridLength(0);
            Grid.SetColumn(Side, wide ? 1 : 0);
            Grid.SetRow(Side, wide ? 0 : 1);
            double between = wide ? Math.Min(88, size.Width * 0.06) : 0;
            Side.Margin = new Thickness(between, wide ? 0 : 4, 0, 0);

            SurahBox.Visibility = wide && height > 520 ? Visibility.Visible : Visibility.Collapsed;
            Following.SetValue(HeightProperty, wide && height > 600 ? double.NaN : 0.0);
            Seek.Height = shown != null && shown.Levels == null ? 64 : wide ? 118 : 92; // only a line needs less room
            bool tight = size.Width - margin * 2 - (wide ? cover + between : 0) < 440;
            foreach (Button button in new[] { Shuffle, Back10, Previous, Next, Forward10, Repeat }) button.Width = tight ? 42 : 48;
            Play.Width = Play.Height = tight ? 68 : 80;
            PlayBox.Margin = new Thickness(tight ? 8 : 16, 0, tight ? 8 : 16, 0);
        }
    }
}
