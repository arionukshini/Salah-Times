using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    /// <summary>One dua to read, to count, and to put into the daily rundown.</summary>
    internal sealed class DuaCard : Border
    {
        private readonly Dua dua;
        private readonly DailyDuas daily;
        private readonly Button place = new Button { Height = 40, VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(14, 0, 0, 0) };
        private readonly Icon placeIcon = new Icon { Size = 17, VerticalAlignment = VerticalAlignment.Center };
        private readonly TextBlock placeText = new TextBlock { FontSize = 14, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };

        public DuaCard(Dua dua, DailyDuas daily)
        {
            this.dua = dua;
            this.daily = daily;
            Background = Palette.Panel.Brush();
            BorderBrush = Palette.Line.Brush();
            BorderThickness = new Thickness(1);
            CornerRadius = new CornerRadius(28);
            Padding = new Thickness(24, 20, 24, 18);
            AutomationProperties.SetName(this, dua.Name);

            var names = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            names.Children.Add(new TextBlock { Text = dua.Name, FontSize = 18, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
            if (dua.When.Length > 0) names.Children.Add(new TextBlock { Text = dua.When, FontSize = 14, Foreground = Palette.Muted.Brush(), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) });

            place.Style = (Style)Application.Current.FindResource("FillButton");
            place.Padding = new Thickness(14, 0, 16, 0);
            place.Content = new StackPanel { Orientation = Orientation.Horizontal, Children = { placeIcon, placeText } };
            place.Click += (sender, args) =>
            {
                if (daily.MomentOf(dua) == null) daily.Add(dua);
                else daily.Remove(dua);
            };
            DockPanel.SetDock(place, Dock.Right);
            var top = new DockPanel { Children = { place, names } };

            var text = new DuaText(0.75, 16, centered: false) { Margin = new Thickness(0, 18, 0, 16) };
            text.Show(dua);

            var bottom = new DockPanel { MinHeight = 44 };
            if (dua.Count > 1)
            {
                var counter = new DuaCounter(dua);
                DockPanel.SetDock(counter, Dock.Right);
                bottom.Children.Add(counter);
            }
            bottom.Children.Add(MakeSource(dua));

            Child = new StackPanel { Children = { top, text, bottom } };
            ShowPlace();
        }

        /// <summary>The button says in which moment of the day it is, and takes it out from there.</summary>
        public void ShowPlace()
        {
            DuaMoment moment = daily.MomentOf(dua);
            placeIcon.Data = (Geometry)Application.Current.FindResource(moment == null ? "IconPlus" : "IconCheck");
            placeIcon.Foreground = (moment == null ? Palette.Muted : Palette.Sky).Brush();
            placeText.Text = moment == null ? Texts.Say("Çdo ditë", "Daily") : moment.Name;
            string help = moment == null ? Texts.Say("Shtoje te duatë e ditës", "Add to the daily duas") : Texts.Say("Hiqe nga duatë e ditës", "Take out of the daily duas");
            place.ToolTip = help;
            AutomationProperties.SetName(place, $"{help}: {dua.Name}");
        }

        /// <summary>The hadith or the verse, which opens on its page in the internet.</summary>
        internal static Button MakeSource(Dua dua)
        {
            var link = new Button
            {
                Style = (Style)Application.Current.FindResource("TextButton"),
                HorizontalAlignment = HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center,
                Padding = new Thickness(0, 6, 8, 6),
                ToolTip = Texts.Say("Hape te ", "Open on ") + dua.Site,
                Content = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    Children =
                    {
                        new Icon { Data = (Geometry)Application.Current.FindResource("IconReading"), Size = 16, VerticalAlignment = VerticalAlignment.Center },
                        new TextBlock { Text = dua.Source, FontSize = 14, FontWeight = FontWeights.Medium, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }
                    }
                }
            };
            AutomationProperties.SetName(link, dua.Source);
            link.Click += (sender, args) => Process.Start(new ProcessStartInfo(dua.Link) { UseShellExecute = true })?.Dispose();
            return link;
        }
    }
}
