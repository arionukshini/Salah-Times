using System.Windows.Media;

namespace SalahTimes.Controls
{
    /// <summary>The colors of Themes/Theme.xaml for the parts that are drawn or animated in code.</summary>
    internal static class Palette
    {
        public static readonly Color Night = Color.FromRgb(0x03, 0x0A, 0x12);
        public static readonly Color Panel = Color.FromRgb(0x09, 0x15, 0x23);
        public static readonly Color Raised = Color.FromRgb(0x0F, 0x20, 0x33);
        public static readonly Color Accent = Color.FromRgb(0x0F, 0x87, 0xF1);
        public static readonly Color Sky = Color.FromRgb(0x68, 0xBC, 0xFF);
        public static readonly Color Ink = Color.FromRgb(0xF3, 0xF8, 0xFD);
        public static readonly Color Muted = Color.FromRgb(0x9C, 0xB3, 0xCA);
        public static readonly Color Faint = Color.FromRgb(0x73, 0x90, 0xAD);
        public static readonly Color Line = Color.FromArgb(0x1F, 0x68, 0xBC, 0xFF);

        public static Color Alpha(this Color color, double alpha) => Color.FromArgb((byte)(alpha * 255), color.R, color.G, color.B);

        public static SolidColorBrush Brush(this Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }
    }
}
