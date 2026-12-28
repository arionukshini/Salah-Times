using System;
using System.Windows;

namespace SalahTimes.Controls
{
    /// <summary>
    /// How the pages use the window. They grow with it up to PageWidth, and a window that is bigger than that
    /// shows everything larger, so a maximized window is as full as a small one.
    /// </summary>
    public static class Sizes
    {
        /// <summary>The widest a page gets. The top bar follows it, so their edges line up.</summary>
        public const double PageWidth = 1500;

        /// <summary>For pages with text and switches, which are hard to read when they are too wide.</summary>
        public const double ReadingWidth = 860;

        private const double RoomyWidth = PageWidth + 40;
        private const double RoomyHeight = 800;
        private const double LargestZoom = 1.75;

        public static double Zoom(Size window)
        {
            double zoom = Math.Min(window.Width / RoomyWidth, window.Height / RoomyHeight);
            return Math.Round(Math.Max(1, Math.Min(LargestZoom, zoom)), 2);
        }
    }
}
