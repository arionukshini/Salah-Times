using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    /// <summary>The way through the Quran: its first page, the reader, the end of a reading, and the reading settings.</summary>
    public partial class QuranPage : UserControl
    {
        private readonly ReadingLog log = ReadingLog.Current;
        private readonly ReadingSync sync = ReadingSync.Current;
        private FrameworkElement view;
        private Window window;
        private bool readBefore; // today, when this reading began

        public QuranPage()
        {
            InitializeComponent();
            view = Home;
            Home.Reading += Read;
            Reader.Closed += EndReading;
            Reader.OptionsWanted += () =>
            {
                Options.Open(null);
                Show(Options);
                Options.Focus(); // or Escape would not reach it
            };
            Finish.Closed += () => Show(Home);
            Options.AddReading(Texts.Say("Cilësimet e leximit", "Reading settings"));
            Options.Closed += () => Show(Reader);
            Loaded += (sender, args) =>
            {
                window = Window.GetWindow(this);
                window.Activated += Return;
                sync.Arrived += ShowArrived;
                Enter();
            };
            Unloaded += (sender, args) =>
            {
                window.Activated -= Return;
                sync.Arrived -= ShowArrived;
            };
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            base.OnPreviewKeyDown(e);
            if (e.Key == Key.Escape && GoBack()) e.Handled = true;
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.ChangedButton == MouseButton.XButton1 && GoBack()) e.Handled = true;
        }

        private async void Enter()
        {
            await QuranText.Load();
            if (!IsLoaded) return;
            Home.Refresh();
            if (view == Home && Home.Visibility != Visibility.Visible)
            {
                Home.Visibility = Visibility.Visible;
                Home.Enter(ms: Motion.Normal);
            }
            OfflineSurahs.Current.Renew();
            sync.Go();
        }

        /// <summary>The user may have read on the phone in the meantime.</summary>
        private void Return(object sender, EventArgs args)
        {
            if (sync.Last is DateTime last && DateTime.UtcNow - last > TimeSpan.FromMinutes(1)) sync.Go();
        }

        private void ShowArrived()
        {
            if (view == Home) Home.Refresh();
            else if (view == Reader) Reader.Follow();
        }

        private void Read(Verse verse)
        {
            readBefore = log.WasRead(ReadingLog.Date);
            Reader.Open(verse);
            Show(Reader);
        }

        private void EndReading(bool finished)
        {
            sync.Go();
            // Without a verse there is nothing to look back at.
            if (finished && Reader.Session.Verses > 0)
            {
                Show(Finish);
                Finish.Show(Reader.Session, !readBefore, Reader.Completed);
            }
            else Show(Home);
        }

        private bool GoBack()
        {
            if (view == Home) return Home.GoBack();
            if (view == Options) return Options.GoBack();
            Show(Home);
            return true;
        }

        private void Show(FrameworkElement next)
        {
            if (next == view) return;
            view.Visibility = Visibility.Collapsed;
            view = next;
            if (next == Home) Home.Refresh();
            next.Visibility = Visibility.Visible;
            next.Enter(ms: Motion.Normal);
        }
    }
}
