using System;
using System.Windows.Media;
using SalahTimes.Core;

namespace SalahTimes.Controls
{
    /// <summary>The colors of the reader: a soft light behind the verse, and the bar and the button in the same color.</summary>
    internal sealed class ReaderTheme
    {
        private readonly string albanian;
        private readonly string english;

        private ReaderTheme(string albanian, string english, Color color, double light)
        {
            this.albanian = albanian;
            this.english = english;
            Color = color;
            Light = light;
        }

        // The place in this list is what the settings remember.
        public static readonly ReaderTheme[] All =
        {
            new ReaderTheme("Nata", "Night", Palette.Accent, 0.10),
            new ReaderTheme("Vjollca", "Violet", Color.FromRgb(0x7C, 0x4D, 0xF0), 0.42),
            new ReaderTheme("Qelibari", "Amber", Color.FromRgb(0xD9, 0x6B, 0x16), 0.36),
            new ReaderTheme("Trëndafili", "Rose", Color.FromRgb(0xD8, 0x2E, 0x72), 0.36),
            new ReaderTheme("Gjethja", "Leaf", Color.FromRgb(0x14, 0x9A, 0x6B), 0.36)
        };

        public static ReaderTheme Chosen => All[Math.Max(0, Math.Min(All.Length - 1, ReaderSettings.Current.Theme))];

        public string Name => Texts.Say(albanian, english);
        public Color Color { get; }
        private double Light { get; }

        /// <summary>Comes from two corners and is gone at the edges, so the page goes over into the window.</summary>
        public Brush Glow(bool second)
        {
            var brush = new RadialGradientBrush(Color.Alpha(second ? Light * 0.7 : Light), Color.Alpha(0))
            {
                Center = second ? new System.Windows.Point(0.92, 0.8) : new System.Windows.Point(0.12, 0.2),
                RadiusX = 0.55,
                RadiusY = 0.62
            };
            brush.GradientOrigin = brush.Center;
            brush.Freeze();
            return brush;
        }
    }
}
