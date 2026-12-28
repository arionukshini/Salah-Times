using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    /// <summary>The same Quran reading on all devices of the user, with a code instead of an account.</summary>
    internal sealed class SyncSection : SettingsSection
    {
        private readonly ReadingSync sync = ReadingSync.Current;
        private TextBlock status;
        private bool on;
        private bool joining;

        public SyncSection()
        {
            Build();
            Loaded += (sender, args) =>
            {
                sync.Changed += Follow;
                Follow();
            };
            Unloaded += (sender, args) => sync.Changed -= Follow;
        }

        private void Follow()
        {
            if (joining) return;
            if (on != sync.IsOn) Build();
            else ShowStatus();
        }

        private void Build()
        {
            Children.Clear();
            status = null;
            on = sync.IsOn;
            if (on) BuildOn();
            else BuildOff();
        }

        private void BuildOff()
        {
            StartCard();
            Button start = MakeButton("Ndize", "Turn on");
            start.Click += (sender, args) => sync.TurnOn();
            AddRow("I njëjti lexim në çdo pajisje", "The same reading on every device",
                "Vendi i leximit kryesor, ajetet, hasanatet, koha, qëllimi, të shënuarat dhe shkurtoret. Asgjë tjetër nga aplikacioni.",
                "The place of your main recitation, verses, hasanat, time, goal, bookmarks and shortcuts. Nothing else of the app.", start);

            StartCard();
            AddRow("E ke ndezur në një pajisje tjetër?", "Is it on on another device?", "Shkruaje këtu kodin e saj.", "Type its code here.");
            var box = new TextBox
            {
                Style = Find("DuaBox"), FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 17, MaxLength = 40, CharacterCasing = CharacterCasing.Upper,
                Foreground = Palette.Ink.Brush(), CaretBrush = Palette.Sky.Brush(), SelectionBrush = Palette.Accent.Brush(), Padding = new Thickness(16, 0, 16, 0), VerticalContentAlignment = VerticalAlignment.Center
            };
            Say.Bind(box, AutomationProperties.NameProperty, "Kodi i pajisjes tjetër", "Code of the other device");
            var edge = new Border { Height = 44, CornerRadius = new CornerRadius(22), Background = Color.FromArgb(0x66, 0x03, 0x0A, 0x12).Brush(), BorderBrush = Palette.Line.Brush(), BorderThickness = new Thickness(1), Child = box };
            box.GotKeyboardFocus += (sender, args) => edge.BorderBrush = Palette.Accent.Brush();
            box.LostKeyboardFocus += (sender, args) => edge.BorderBrush = Palette.Line.Brush();
            Button join = MakeButton("Lidhe", "Connect");
            join.Margin = new Thickness(10, 0, 0, 0);
            TextBlock problem = new TextBlock { Style = Find("Note"), Foreground = Palette.Sky.Brush(), Margin = new Thickness(4, 8, 0, 6), Visibility = Visibility.Collapsed };
            join.Click += async (sender, args) => await Join();
            box.KeyDown += async (sender, args) =>
            {
                if (args.Key == Key.Enter) await Join();
            };
            var line = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            DockPanel.SetDock(join, Dock.Right);
            line.Children.Add(join);
            line.Children.Add(edge);
            Add(line);
            Add(problem);
            if (sync.WasDeleted) Tell(Texts.Say("Kodi i mëparshëm u fshi nga një pajisje tjetër.", "The last code was deleted from another device."));
            Children.Add(MakeNote("Pa llogari dhe pa emër. Në server ruhet vetëm leximi, dhe mund ta fshish kur të duash.", "No account and no name. Only the reading is on the server, and you can delete it at any time."));

            async Task Join()
            {
                if (joining) return;
                joining = true;
                join.IsEnabled = false;
                string reason = await sync.Join(box.Text);
                joining = false;
                join.IsEnabled = true;
                if (reason == null) Follow();
                else Tell(reason);
            }

            void Tell(string text)
            {
                problem.Text = text;
                problem.Visibility = Visibility.Visible;
            }
        }

        private void BuildOn()
        {
            AddHeading("Kodi yt", "Your code", "Shkruaje te Sinkronizimi në pajisjen tjetër. Kush e ka, e sheh leximin tënd, prandaj mos ia trego askujt.", "Type it in Sync on your other device. Whoever has it sees your reading, so keep it to yourself.");
            StartCard();
            var code = new TextBlock { Text = sync.Code, FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 22, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
            Button copy = MakeButton("Kopjo", "Copy");
            copy.Click += (sender, args) =>
            {
                Clipboard.SetDataObject(sync.Code);
                copy.Content = Texts.Say("U kopjua", "Copied");
                var back = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
                back.Tick += (timer, tick) =>
                {
                    back.Stop();
                    Say.Bind(copy, ContentControl.ContentProperty, "Kopjo", "Copy");
                };
                back.Start();
            };
            var line = new DockPanel { Margin = new Thickness(0, 14, 0, 14) };
            DockPanel.SetDock(copy, Dock.Right);
            line.Children.Add(copy);
            line.Children.Add(code);
            Add(line);

            StartCard();
            Button now = MakeButton("Tani", "Now");
            now.Click += (sender, args) => sync.Go();
            status = new TextBlock { Style = Find("Note") };
            ((StackPanel)AddRow("Gjendja", "Status", null, null, now).Children[1]).Children.Add(status);
            ShowStatus();

            StartCard();
            Button stop = MakeButton("Ndale", "Stop");
            stop.Click += (sender, args) => sync.TurnOff();
            AddRow("Ndale në këtë kompjuter", "Stop on this computer", "Pajisjet e tjera vazhdojnë me të njëjtin kod.", "The other devices go on with the same code.", stop);
            Button delete = MakeButton("Fshije", "Delete");
            delete.Click += async (sender, args) =>
            {
                if (delete.Tag == null)
                {
                    delete.Tag = "Asked";
                    delete.Content = Texts.Say("Po, fshije", "Yes, delete it");
                    return;
                }
                delete.IsEnabled = false;
                if (await sync.Delete()) return;
                delete.IsEnabled = true;
                delete.Tag = null;
                delete.Content = Texts.Say("Provo përsëri", "Try again");
            };
            AddRow("Fshije nga serveri", "Delete it from the server", "Ndalet në të gjitha pajisjet. Çka ke lexuar mbetet në këtë kompjuter.", "It ends on all devices. What you have read stays on this computer.", delete);
        }

        private void ShowStatus()
        {
            if (status == null) return;
            string last = sync.Last is DateTime time ? PrayerTimes.Clock(time) : null;
            status.Text = sync.State == SyncState.Working ? Texts.Say("Po sinkronizohet…", "Syncing…")
                : sync.State == SyncState.Offline ? Texts.Say("Nuk ka internet. Provohet përsëri vetë.", "There is no internet. It tries again by itself.")
                : sync.State == SyncState.Refused ? Texts.Say("Serveri nuk u përgjigj. Provohet përsëri vetë.", "The server did not answer. It tries again by itself.")
                : last == null ? "" : Texts.Say($"Për herë të fundit në {last}.", $"Last time at {last}.");
        }

        private static Button MakeButton(string albanian, string english)
        {
            var button = new Button { Style = Find("FillButton"), Foreground = Palette.Sky.Brush(), Padding = new Thickness(20, 0, 20, 0) };
            Say.Bind(button, ContentControl.ContentProperty, albanian, english);
            return button;
        }
    }
}
