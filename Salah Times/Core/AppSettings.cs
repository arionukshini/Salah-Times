using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace SalahTimes.Core
{
    [DataContract]
    public sealed class AppSettings
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunName = "Salah Times";

        private static readonly string LocalData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        private static readonly string FilePath = Path.Combine(LocalData, "Salah Times", "settings.json");

        public static readonly int[] LeadTimes = { 5, 10, 15, 20, 25, 30 };

        [DataMember(Name = "city")] private string cityName;
        [DataMember(Name = "notifyAtTime")] public bool NotifyAtTime;
        [DataMember(Name = "notifyBefore")] public bool NotifyBefore;
        [DataMember(Name = "beforeMinutes")] public int BeforeMinutes;
        [DataMember(Name = "keepInTray")] public bool KeepInTray;
        [DataMember(Name = "trayHintShown")] public bool TrayHintShown;
        [DataMember(Name = "windowWidth")] public double WindowWidth;
        [DataMember(Name = "windowHeight")] public double WindowHeight;
        [DataMember(Name = "windowMaximized")] public bool WindowMaximized;

        private AppSettings() => SetDefaults(default);

        public City City
        {
            get => PrayerTimes.FindCity(cityName);
            set => cityName = value.Name;
        }

        /// <summary>Lives in the registry, where Windows looks for it, and not in the file.</summary>
        public bool StartWithWindows
        {
            get
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKey))
                {
                    return key?.GetValue(RunName) != null;
                }
            }
            set
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (value) key.SetValue(RunName, RunCommand);
                    else key.DeleteValue(RunName, false);
                }
            }
        }

        private static string RunCommand => $"\"{Assembly.GetExecutingAssembly().Location}\" {App.TrayArgument}";

        public static AppSettings Load()
        {
            AppSettings settings = ReadFile() ?? new AppSettings { cityName = ReadOldCity() };
            if (!LeadTimes.Contains(settings.BeforeMinutes)) settings.BeforeMinutes = 10;
            // The app is portable, so follow it when its folder was moved.
            if (settings.StartWithWindows) settings.StartWithWindows = true;
            return settings;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                string draft = FilePath + ".new";
                using (FileStream stream = File.Create(draft)) Json.Write(stream, this);
                if (File.Exists(FilePath)) File.Replace(draft, FilePath, null);
                else File.Move(draft, FilePath);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                // The choice still holds until the app closes.
            }
        }

        [OnDeserializing]
        private void SetDefaults(StreamingContext context)
        {
            NotifyAtTime = true;
            BeforeMinutes = 10;
            KeepInTray = true;
        }

        private static AppSettings ReadFile()
        {
            try
            {
                using (FileStream stream = File.OpenRead(FilePath)) return Json.Read<AppSettings>(stream);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException || error is SerializationException)
            {
                return null;
            }
        }

        /// <summary>Version 2 kept the city in its own user.config file.</summary>
        private static string ReadOldCity()
        {
            try
            {
                return new DirectoryInfo(Path.Combine(LocalData, "Salah_Times"))
                    .EnumerateFiles("user.config", SearchOption.AllDirectories)
                    .OrderByDescending(file => file.LastWriteTimeUtc)
                    .Select(file => Regex.Match(File.ReadAllText(file.FullName), "\"SelectedCity\".*?<value>(.*?)</value>", RegexOptions.Singleline))
                    .FirstOrDefault(match => match.Success)?.Groups[1].Value;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                return null;
            }
        }
    }
}
