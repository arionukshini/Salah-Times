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
        private readonly DeviceSync sync = DeviceSync.Current;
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
            AddRow("Kurani dhe duatë, njësoj në çdo pajisje", "Quran and duas, the same on every device",
                "Leximi kryesor, ajetet, hasanatet, koha, qëllimi, të shënuarat, shkurtoret dhe duatë e ditës. Asgjë tjetër nga aplikacioni.",
                "The main recitation, verses, hasanat, time, goal, bookmarks, shortcuts and the daily duas. Nothing else of the app.", start);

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
            Children.Add(MakeNote("Pa llogari dhe pa emër. Në server ruhen vetëm këto, dhe mund ta fshish kur të duash.", "No account and no name. Only these are on the server, and you can delete it at any time."));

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
            AddHeading("Lidhe një pajisje tjetër", "Connect another device", "Kush e ka këtë kod, e sheh leximin dhe duatë e tua, prandaj mos ia trego askujt.", "Whoever has this code sees your reading and your duas, so keep it to yourself.");
            StartCard();
            var qr = new QrView(sync.Address) { Width = 188, Height = 188, Margin = new Thickness(0, 14, 26, 14), VerticalAlignment = VerticalAlignment.Top };
            Say.Bind(qr, AutomationProperties.NameProperty, "Kodi QR për telefonin", "QR code for your phone");
            var code = new TextBlock { Text = sync.Code, FontFamily = new FontFamily("Cascadia Mono, Consolas"), FontSize = 19, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 12) };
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
            copy.HorizontalAlignment = HorizontalAlignment.Left;
            var scan = new TextBlock { Style = Find("RowTitle") };
            Say.Bind(scan, TextBlock.TextProperty, "Skanoje me telefon", "Scan it with your phone");
            var how = new TextBlock { Style = Find("Note"), Margin = new Thickness(0, 0, 0, 16) };
            Say.Bind(how, TextBlock.TextProperty, "Hape kamerën e iPhone dhe drejtoje te kodi.", "Open the camera of your iPhone and point it at the code.");
            var type = new TextBlock { Style = Find("Note") };
            Say.Bind(type, TextBlock.TextProperty, "Ose shkruaje te Sinkronizimi në pajisjen tjetër:", "Or type it in Sync on the other device:");
            // Next to each other, or one under the other in a narrow window.
            Add(new WrapPanel { Children = { qr, new StackPanel { MaxWidth = 330, Margin = new Thickness(0, 14, 0, 14), VerticalAlignment = VerticalAlignment.Center, Children = { scan, how, type, code, copy } } } });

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
