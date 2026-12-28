using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using SalahTimes.Core;

namespace SalahTimes.Controls
{
    /// <summary>Counts with every tap how many times a dua was said, and starts over after the last one.</summary>
    internal sealed class DuaCounter : Button
    {
        private readonly int count;
        private readonly Ring ring = new Ring { Width = 22, Height = 22, Thickness = 2.5, Foreground = Palette.Sky.Brush(), VerticalAlignment = VerticalAlignment.Center };
        private readonly TextBlock text = new TextBlock { FontWeight = FontWeights.SemiBold, Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
        private int said;

        public DuaCounter(int count)
        {
            this.count = count;
            Style = (Style)Application.Current.FindResource("FillButton");
            Padding = new Thickness(12, 0, 18, 0);
            Typography.SetNumeralAlignment(text, FontNumeralAlignment.Tabular);
            Content = new StackPanel { Orientation = Orientation.Horizontal, Children = { ring, text } };
            ToolTip = Texts.Say("Prek sa herë që e thua", "Tap each time you say it");
            Show();
        }

        protected override void OnClick()
        {
            base.OnClick();
            said = said >= count ? 0 : said + 1;
            Show();
        }

        private void Show()
        {
            text.Text = $"{said} / {count}";
            ring.Animate(Ring.ShareProperty, (double)said / count);
            AutomationProperties.SetName(this, $"{Texts.Say("Numëruesi", "Counter")}: {said} {Texts.Say("nga", "of")} {count}");
        }
    }
}
