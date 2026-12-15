using System;
using System.Drawing;
using System.Windows.Forms;

namespace SalahTimes.Core
{
    /// <summary>The icon next to the Windows clock and its menu.</summary>
    internal sealed class TrayIcon : IDisposable
    {
        private readonly NotifyIcon icon;
        private readonly ToolStripMenuItem next;
        private readonly ToolStripItem play;
        private readonly ToolStripItem show;
        private readonly ToolStripItem quit;

        public TrayIcon(Action open, Action togglePlayer, Action exit)
        {
            next = new ToolStripMenuItem { Enabled = false };
            var menu = new ContextMenuStrip
            {
                Renderer = new DarkRenderer(),
                ShowImageMargin = false,
                Font = new Font("Segoe UI", 10F),
                Padding = new Padding(4, 6, 4, 6)
            };
            menu.Items.Add(next);
            menu.Items.Add(new ToolStripSeparator());
            play = menu.Items.Add("", null, (sender, args) => togglePlayer());
            play.Available = false;
            show = menu.Items.Add("", null, (sender, args) => open());
            quit = menu.Items.Add("", null, (sender, args) => exit());
            Translate();
            foreach (ToolStripItem item in menu.Items) item.Padding = new Padding(8, 5, 8, 5);
            menu.HandleCreated += (sender, args) => Native.RoundCorners(menu.Handle);

            using (var stream = System.Windows.Application.GetResourceStream(new Uri("pack://application:,,,/icon.ico")).Stream)
            {
                icon = new NotifyIcon { Icon = new Icon(stream, SystemInformation.SmallIconSize), ContextMenuStrip = menu };
            }
            icon.MouseClick += (sender, args) =>
            {
                if (args.Button == MouseButtons.Left) open();
            };
            icon.BalloonTipClicked += (sender, args) => open();
        }

        public bool Visible
        {
            set => icon.Visible = value;
        }

        public void Translate()
        {
            show.Text = Texts.Say("Hape Salah Times", "Open Salah Times");
            quit.Text = Texts.Say("Dil", "Quit");
        }

        public void SetNext(string prayer, string remaining)
        {
            next.Text = prayer;
            icon.Text = $"{prayer}\n{remaining}";
        }

        /// <summary>Lets the recitation be paused from the menu, also while the window is closed.</summary>
        public void SetPlayer(string name, bool playing)
        {
            play.Available = name != null;
            play.Text = (playing ? Texts.Say("Ndale: ", "Pause: ") : Texts.Say("Vazhdo: ", "Resume: ")) + name?.Replace("&", "&&");
        }

        public void ShowBalloon(string title, string text)
        {
            icon.Visible = true;
            icon.ShowBalloonTip(10000, title, text, ToolTipIcon.None);
        }

        public void Dispose()
        {
            icon.Visible = false;
            icon.ContextMenuStrip.Dispose();
            icon.Dispose();
        }

        private sealed class DarkRenderer : ToolStripProfessionalRenderer
        {
            private static readonly Color Back = Color.FromArgb(11, 26, 43);
            private static readonly Color Hover = Color.FromArgb(15, 135, 241);
            private static readonly Color Line = Color.FromArgb(28, 52, 78);

            protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) => e.Graphics.Clear(Back);

            protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
            {
                using (var pen = new Pen(Line)) e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            }

            protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
            {
                if (!e.Item.Selected || !e.Item.Enabled) return;
                using (var brush = new SolidBrush(Hover)) e.Graphics.FillRectangle(brush, 3, 0, e.Item.Width - 6, e.Item.Height);
            }

            protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
            {
                using (var pen = new Pen(Line)) e.Graphics.DrawLine(pen, 10, e.Item.Height / 2, e.Item.Width - 10, e.Item.Height / 2);
            }

            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                // Disabled text is drawn by Windows in gray, so every item is drawn here.
                Color color = e.Item.Enabled ? Color.FromArgb(243, 248, 253) : Color.FromArgb(104, 188, 255);
                TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, e.TextRectangle, color, e.TextFormat);
            }
        }
    }
}
