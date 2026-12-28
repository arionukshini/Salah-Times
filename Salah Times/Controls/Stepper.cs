using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace SalahTimes.Controls
{
    /// <summary>A value between two round buttons: one step less, one step more.</summary>
    public sealed class Stepper : StackPanel
    {
        private readonly TextBlock text = new TextBlock
        {
            FontWeight = FontWeights.Medium,
            TextAlignment = TextAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(8, 0, 8, 0)
        };

        private Button less, more;

        public Stepper()
        {
            Orientation = Orientation.Horizontal;
            HorizontalAlignment = HorizontalAlignment.Right;
            Typography.SetNumeralAlignment(text, FontNumeralAlignment.Tabular);
        }

        /// <summary>One less or one more.</summary>
        public event Action<int> Stepped;

        /// <summary>For things without an order, like names: arrows and not minus and plus.</summary>
        public bool Arrows { get; set; }

        public double TextWidth { get => text.Width; set => text.Width = value; }

        public string Text { get => text.Text; set => text.Text = value; }

        /// <summary>What it changes, for those who listen to the screen.</summary>
        public void Describe(string what)
        {
            if (less == null)
            {
                Children.Add(less = Make(Arrows ? "IconChevronLeft" : "IconMinus", -1));
                Children.Add(text);
                Children.Add(more = Make(Arrows ? "IconChevronRight" : "IconPlus", 1));
            }
            AutomationProperties.SetName(less, what + " −");
            AutomationProperties.SetName(more, what + " +");
        }

        private Button Make(string icon, int step)
        {
            var button = new Button
            {
                Style = (Style)Application.Current.FindResource("FillButton"),
                Width = 40,
                Height = 40,
                Content = new Icon { Data = (Geometry)Application.Current.FindResource(icon), Size = 18 }
            };
            button.Click += (sender, args) => Stepped?.Invoke(step);
            return button;
        }
    }
}
