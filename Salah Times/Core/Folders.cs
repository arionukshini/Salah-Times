using System;
using System.IO;

namespace SalahTimes.Core
{
    /// <summary>Where the app keeps its files. A debug build has its own place, so it never touches the real ones.</summary>
    internal static class Folders
    {
#if DEBUG
        public const string AppName = "Salah Times Debug";
#else
        public const string AppName = "Salah Times";
#endif

        public static readonly string LocalData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        public static readonly string Data = Path.Combine(LocalData, AppName);

        public static string File(string name) => Path.Combine(Data, name);
    }
}
