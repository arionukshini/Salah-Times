using System;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace SalahTimes.Core
{
    internal static class Native
    {
        private const int DarkMode = 20;
        private const int CornerPreference = 33;
        private const int BorderColor = 34;
        private const int CaptionColor = 35;
        private const int TextColor = 36;

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        [DllImport("psapi.dll")]
        private static extern bool EmptyWorkingSet(IntPtr process);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SetCurrentProcessExplicitAppUserModelID(string id);

        public static void SetAppId(string id) => SetCurrentProcessExplicitAppUserModelID(id);

        /// <summary>Title bar in the app's own color. Windows 10 only knows "dark" and skips the rest.</summary>
        public static void StyleTitleBar(IntPtr window)
        {
            Set(window, DarkMode, 1);
            Set(window, CaptionColor, 0x1F1005); // 0xBBGGRR, the color at the top of the page
            Set(window, BorderColor, 0x3A2412);
            Set(window, TextColor, 0xCAB39C);
        }

        /// <summary>The title bar follows what is below it.</summary>
        public static void ColorTitleBar(IntPtr window, System.Windows.Media.Color color)
        {
            int value = color.B << 16 | color.G << 8 | color.R;
            Set(window, CaptionColor, value);
            Set(window, BorderColor, value);
        }

        public static void RoundCorners(IntPtr window) => Set(window, CornerPreference, 2);

        /// <summary>Gives the memory the window used back to Windows.</summary>
        public static void FreeMemory()
        {
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            using (Process process = Process.GetCurrentProcess()) EmptyWorkingSet(process.Handle);
        }

        private static void Set(IntPtr window, int attribute, int value) =>
            DwmSetWindowAttribute(window, attribute, ref value, sizeof(int));
    }
}
