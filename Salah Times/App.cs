using System;
using System.Diagnostics;
using System.Reflection;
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
        private const string InstanceName = "SalahTimes.3";

        private readonly EventWaitHandle showRequest;
        private AppSettings settings;
        private Reminders reminders;
        private Toasts toasts;
        private TrayIcon tray;
        private MainWindow window;

        private App(EventWaitHandle showRequest)
        {
            this.showRequest = showRequest;
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
        }

        internal static string VersionText => Assembly.GetExecutingAssembly().GetName().Version.ToString(3);

        [STAThread]
        public static void Main()
        {
            using (var mutex = new Mutex(true, InstanceName, out bool first))
            using (var showRequest = new EventWaitHandle(false, EventResetMode.AutoReset, InstanceName + ".Show"))
            {
                if (!first && !(Environment.CommandLine.EndsWith(ClosedArgument) && WaitForExit(mutex)))
                {
                    // Already running, maybe hidden next to the clock: bring that one up.
                    showRequest.Set();
                    return;
                }
                new App(showRequest).Run();
                GC.KeepAlive(mutex);
            }
        }

        /// <summary>Waits for the app that started this one to close, see WindowClosed.</summary>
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
            tray = new TrayIcon(OpenWindow, Shutdown);
            toasts = new Toasts(() => Dispatcher.BeginInvoke(new Action(OpenWindow)), tray.ShowBalloon);
            reminders = new Reminders(settings, toasts.Show, UpdateNext);

            bool hidden = Array.IndexOf(e.Args, TrayArgument) >= 0;
            if (hidden) FreeMemorySoon();
            else OpenWindow();
            if (hidden && Array.IndexOf(e.Args, ClosedArgument) >= 0) ShowTrayHint();
            tray.Visible = hidden || settings.KeepInTray;
            reminders.Check();

            ThreadPool.RegisterWaitForSingleObject(showRequest, (state, timedOut) => Dispatcher.BeginInvoke(new Action(OpenWindow)), null, -1, false);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            tray.Dispose();
            base.OnExit(e);
        }

        internal void SettingsChanged()
        {
            settings.Save();
            tray.Visible = settings.KeepInTray;
            reminders.Check();
        }

        internal void TestNotification()
        {
            Prayer next = PrayerTimes.Next(DateTime.UtcNow, settings.City);
            toasts.Show("Njoftimet funksionojnë", $"{next.Name} hyn në {PrayerTimes.Clock(next.At)}, {settings.City}");
        }

        private void OpenWindow()
        {
            if (window == null)
            {
                if (Resources.MergedDictionaries.Count == 0)
                {
                    Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Themes/Theme.xaml") });
                }
                window = new MainWindow(settings);
                window.Closed += (sender, args) => WindowClosed();
                window.Show();
                UpdateNext(DateTime.UtcNow);
            }
            if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
            window.Activate();
        }

        private void WindowClosed()
        {
            window = null;
            settings.Save();
            // WPF keeps about 100 MB once it has shown a window. A fresh start next to the clock
            // gives all of it back.
            if (settings.KeepInTray) Process.Start(Assembly.GetExecutingAssembly().Location, TrayArgument + " " + ClosedArgument);
            Shutdown();
        }

        private void ShowTrayHint()
        {
            if (settings.TrayHintShown) return;
            settings.TrayHintShown = true;
            settings.Save();
            toasts.Show("Salah Times vazhdon në sfond", "Hape nga ikona pranë orës. Mund ta ndalësh te Cilësimet.");
        }

        private void UpdateNext(DateTime now)
        {
            Prayer next = PrayerTimes.Next(now, settings.City);
            var left = TimeSpan.FromMinutes(Math.Ceiling((next.At - now).TotalMinutes));
            string text = $"{next.Name} {PrayerTimes.Clock(next.At)}";
            tray.SetNext(text, left.Hours > 0 ? $"edhe {left.Hours} orë {left.Minutes} min" : $"edhe {left.Minutes} min");
            if (window != null) window.Title = $"{text} – Salah Times";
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
