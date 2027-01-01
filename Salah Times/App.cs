using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime;
using System.Threading;
using System.Windows;
using System.Windows.Threading;
using SalahTimes.Core;

namespace SalahTimes
{
    public sealed class App : Application
    {
        internal const string TrayArgument = "--tray";
        private const string ClosedArgument = "--closed";
        private const string QuitArgument = "--quit";
#if DEBUG
        private const string InstanceName = "SalahTimes.3.Debug";
#else
        private const string InstanceName = "SalahTimes.3";
#endif

        // Each one uses what is in the ones before it.
        private static readonly string[] Themes = { "Icons", "Theme", "Player", "Quran", "Reader", "Settings", "Dua" };

        private readonly EventWaitHandle showRequest;
        private readonly EventWaitHandle quitRequest;
        private AppSettings settings;
        private Reminders reminders;
        private Toasts toasts;
        private TrayIcon tray;
        private MainWindow window;
        private Recitations recitations;
        private AudioPlayer player;
        private Downloads downloads;
        private DispatcherTimer rest;
        private bool quitting;

        private App(EventWaitHandle showRequest, EventWaitHandle quitRequest)
        {
            this.showRequest = showRequest;
            this.quitRequest = quitRequest;
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
        }

        internal static string VersionText => Assembly.GetExecutingAssembly().GetName().Version.ToString(3);

        internal Recitations Recitations => recitations ?? (recitations = new Recitations(RecitationSettings.Load()));

        internal AudioPlayer Player
        {
            get
            {
                if (player == null)
                {
                    player = new AudioPlayer(Recitations.Settings);
                    player.Changed += PlayerChanged;
                }
                return player;
            }
        }

        internal Downloads Downloads
        {
            get
            {
                if (downloads == null)
                {
                    downloads = new Downloads(Recitations, item => Player.LetGo(item));
                    downloads.Changed += LeaveSoon;
                }
                return downloads;
            }
        }

        /// <summary>What is playing or on its way to the disk goes on without the window.</summary>
        private bool Busy => player?.Playing == true || player?.Loading == true || downloads?.Left > 0;

        [STAThread]
        public static void Main(string[] args)
        {
            StartFaster();
            using (var mutex = new Mutex(true, InstanceName, out bool first))
            using (var showRequest = new EventWaitHandle(false, EventResetMode.AutoReset, InstanceName + ".Show"))
            using (var quitRequest = new EventWaitHandle(false, EventResetMode.AutoReset, InstanceName + ".Quit"))
            {
                if (Array.IndexOf(args, QuitArgument) >= 0)
                {
                    // The installer needs the app closed before it can replace it.
                    if (first) return;
                    quitRequest.Set();
                    WaitForExit(mutex);
                    return;
                }
                if (!first && !(Array.IndexOf(args, ClosedArgument) >= 0 && WaitForExit(mutex)))
                {
                    // Already running, maybe hidden next to the clock: bring that one up.
                    showRequest.Set();
                    return;
                }
                new App(showRequest, quitRequest).Run();
                GC.KeepAlive(mutex);
            }
        }

        /// <summary>Remembers what the last start needed, and prepares it on the other cores of the processor.</summary>
        private static void StartFaster()
        {
            try
            {
                Directory.CreateDirectory(Folders.Data);
                ProfileOptimization.SetProfileRoot(Folders.Data);
                ProfileOptimization.StartProfile("startup.profile");
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                // It starts without that too.
            }
        }

        /// <summary>Waits for the running app to close.</summary>
        private static bool WaitForExit(Mutex mutex)
        {
            try
            {
                return mutex.WaitOne(TimeSpan.FromSeconds(10));
            }
            catch (AbandonedMutexException)
            {
                return true;
            }
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            Native.SetAppId(Toasts.AppId);
            settings = AppSettings.Load();
            tray = new TrayIcon(OpenWindow, () => Player.Toggle(), Quit);
            toasts = new Toasts(() => Dispatcher.BeginInvoke(new Action(OpenWindow)), tray.ShowBalloon);
            reminders = new Reminders(settings, toasts.Show, UpdateNext);

            bool hidden = Array.IndexOf(e.Args, TrayArgument) >= 0;
            if (hidden) FreeMemorySoon();
            else OpenWindow();
            if (hidden && Array.IndexOf(e.Args, ClosedArgument) >= 0) ShowTrayHint();
            tray.Visible = hidden || settings.KeepInTray;
            reminders.Check();

            ThreadPool.RegisterWaitForSingleObject(showRequest, (state, timedOut) => Dispatcher.BeginInvoke(new Action(OpenWindow)), null, -1, false);
            ThreadPool.RegisterWaitForSingleObject(quitRequest, (state, timedOut) => Dispatcher.BeginInvoke(new Action(Quit)), null, -1, true);
        }

        protected override void OnSessionEnding(SessionEndingCancelEventArgs e)
        {
            quitting = true;
            player?.Remember();
            Json.Finish();
            base.OnSessionEnding(e);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            player?.Remember();
            tray.Dispose();
            Json.Finish();
            base.OnExit(e);
        }

        internal void SettingsChanged()
        {
            settings.Save();
            tray.Visible = settings.KeepInTray;
            reminders.Check();
        }

        /// <summary>Brings the names and texts that are already on the screen up to date.</summary>
        internal void LanguageChanged()
        {
            tray.Translate();
            recitations?.Rename();
            player?.Rename();
            window?.Translate();
        }

        internal void TestNotification()
        {
            Prayer next = PrayerTimes.Next(DateTime.UtcNow, settings.City);
            toasts.Show(
                Texts.Say("Njoftimet funksionojnë", "Notifications work"),
                $"{next.Name} {Texts.Say("hyn në", "begins at")} {PrayerTimes.ClockIn(next.At, settings.City)}");
        }

        private void OpenWindow()
        {
            if (window == null)
            {
                if (Resources.MergedDictionaries.Count == 0)
                {
                    foreach (string theme in Themes)
                    {
                        Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri($"pack://application:,,,/Themes/{theme}.xaml") });
                    }
                }
                window = new MainWindow(settings);
                window.Closed += (sender, args) => WindowClosed();
                window.Show();
                UpdateNext(DateTime.UtcNow);
                Downloads.Resume();
            }
            if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
            window.Activate();
        }

        private async void Quit()
        {
            quitting = true;
            window?.Hide();
            await DeviceSync.Current.Finish();
            Shutdown();
        }

        private async void WindowClosed()
        {
            window = null;
            settings.Save();
            await DeviceSync.Current.Finish();
            // It may have been opened again in the meantime.
            if (window == null && !quitting && !(settings.KeepInTray && Busy)) Leave();
        }

        private void Leave()
        {
            // WPF keeps about 100 MB once it has shown a window. A fresh start next to the clock
            // gives all of it back.
            if (settings.KeepInTray) Process.Start(Assembly.GetExecutingAssembly().Location, TrayArgument + " " + ClosedArgument);
            Shutdown();
        }

        private void PlayerChanged()
        {
            tray.SetPlayer(player.Current?.FullName, player.Playing);
            LeaveSoon();
        }

        /// <summary>Paused without a window: waits a little, it may go on from the keyboard.</summary>
        private void LeaveSoon()
        {
            if (window != null || Busy || rest != null) return;
            rest = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
            rest.Tick += (sender, args) =>
            {
                rest.Stop();
                rest = null;
                if (window == null && !Busy) Leave();
            };
            rest.Start();
        }

        private void ShowTrayHint()
        {
            if (settings.TrayHintShown) return;
            settings.TrayHintShown = true;
            settings.Save();
            toasts.Show(
                Texts.Say("Salah Times vazhdon në sfond", "Salah Times keeps running"),
                Texts.Say("Hape nga ikona pranë orës. Mund ta ndalësh te Cilësimet.", "Open it from the icon next to the clock. You can turn this off in the settings."));
        }

        private void UpdateNext(DateTime now)
        {
            Prayer next = PrayerTimes.Next(now, settings.City);
            TimeSpan left = next.At - now; // whole minutes, like the big clock of the first page
            string hours = left.Hours > 0 ? $"{left.Hours} {Texts.Say("orë", "h")} " : "";
            string time = left.TotalMinutes < 1 ? Texts.Say("më pak se 1 min", "less than 1 min") : $"{hours}{left.Minutes} min";
            tray.SetNext($"{next.Name} {PrayerTimes.Clock(next.At)}", Texts.Say($"edhe {time}", $"{time} left"));
            if (window != null) window.Title = Texts.Say($"{next.Name} edhe {time}", $"{next.Name} in {time}") + " – Salah Times";
        }

        private void FreeMemorySoon()
        {
            var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            timer.Tick += (sender, args) =>
            {
                timer.Stop();
                if (window == null) Native.FreeMemory();
            };
            timer.Start();
        }
    }
}
