using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace SalahTimes.Core
{
    /// <summary>One recording: which surah and verses, by whom, and where the sound is.</summary>
    public sealed class Recitation : INotifyPropertyChanged
    {
        private static readonly Regex Parts = new Regex(@"^(?:Surah )?(.+?)(?: \(([^()]+)\))?$");

        private Words albanian;
        private Words english;
        private string artist;
        private ImageSource thumb;
        private bool current;
        private bool playing;
        private bool favorite;

        private Recitation() { }

        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>The name of the file. Favorites and the last one heard are remembered by it.</summary>
        public string Id { get; private set; }

        /// <summary>A file for now. A web address plays just as well once the recordings are hosted.</summary>
        public Uri Source { get; private set; }

        public string Name => Shown.Name;
        public string Detail => Shown.Detail;
        public string Reciter => artist ?? (Texts.Current.EnglishQuran ? "Unknown Qari" : "Recitues i panjohur");
        public string Arabic => Surah?.Arabic ?? "القرآن الكريم";

        /// <summary>The first surah in it, or null when it goes through many.</summary>
        public Surah Surah { get; private set; }

        public int FirstAyah { get; private set; }
        public TimeSpan Length { get; private set; }
        public string LengthText => Clock(Length);
        public string FullName => Detail.Length == 0 ? Name : $"{Name} ({Detail})";

        /// <summary>Everything the search looks through.</summary>
        internal string SearchText { get; private set; }

        public ImageSource Thumb { get => thumb; private set => Set(ref thumb, value, nameof(Thumb)); }
        public bool Current { get => current; internal set => Set(ref current, value, nameof(Current)); }
        public bool Playing { get => playing; internal set => Set(ref playing, value, nameof(Playing)); }
        public bool Favorite { get => favorite; internal set => Set(ref favorite, value, nameof(Favorite)); }

        private Words Shown => Texts.Current.EnglishQuran ? english : albanian;

        internal static Recitation Read(string path)
        {
            Mp3 file = Mp3.Read(path);
            string title = string.IsNullOrEmpty(file.Title) ? Path.GetFileNameWithoutExtension(path) : file.Title;
            var item = new Recitation
            {
                Id = Path.GetFileName(path),
                Source = new Uri(path),
                Length = file.Length,
                artist = string.IsNullOrEmpty(file.Artist) || file.Artist == "Unknown Qari" ? null : file.Artist,
                Surah = Quran.Surahs.ElementAtOrDefault(file.Track - 1)
            };
            item.Describe(title);
            item.SearchText = Quran.Plain($"{title} {item.albanian.Name} {file.Artist}");
            return item;
        }

        internal static string Clock(TimeSpan time) =>
            time.TotalHours >= 1 ? $"{(int)time.TotalHours}:{time:mm\\:ss}" : $"{time.Minutes}:{time:ss}";

        /// <summary>The names are in another language now.</summary>
        internal void Rename() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));

        /// <summary>Reads the small picture for the list. Runs in the background.</summary>
        internal void LoadThumb()
        {
            if (thumb == null) Thumb = Picture(120);
        }

        internal byte[] ReadCover()
        {
            try
            {
                return Mp3.Read(Source.LocalPath, cover: true).Cover;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                return null;
            }
        }

        /// <summary>The cover, in its own size when no width is given.</summary>
        internal BitmapSource Picture(int width = 0)
        {
            byte[] cover = ReadCover();
            if (cover == null) return null;
            try
            {
                var image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.DecodePixelWidth = width;
                image.StreamSource = new MemoryStream(cover);
                image.EndInit();
                image.Freeze();
                return image;
            }
            catch (Exception error) when (error is NotSupportedException || error is FileFormatException)
            {
                return null;
            }
        }

        /// <summary>The tags are in English, "Surah Al-Ahzab (63-73)". In Albanian that is "El-Ahzab (63–73)".</summary>
        private void Describe(string title)
        {
            title = Regex.Replace(title, @"(?<=\d)-(?=\d)", "–");
            string[] names = title.Split('&').Select(part => part.Trim()).ToArray();
            if (names.Length > 1)
            {
                english = new Words(title, "");
                albanian = new Words(string.Join(" & ", names.Select(InAlbanian)), "");
                return;
            }

            Match parts = Parts.Match(title);
            string detail = parts.Groups[2].Value;
            string name = detail.Length == 0 ? title : title.Substring(0, title.Length - detail.Length - 3);
            if (Surah == null)
            {
                int count = detail.StartsWith("Surahs ") ? detail.Split(',').Length : 0;
                english = count > 0 ? new Words(name, count + " surahs") : new Words(title, "");
                albanian = count > 0 ? new Words("Përmbledhje", count + " sure") : english;
                return;
            }

            Match verses = Regex.Match(detail, @"^\d+");
            if (verses.Success) FirstAyah = int.Parse(verses.Value);
            english = new Words(name, detail);
            albanian = new Words(Surah.Albanian, detail.Replace("Version", "versioni").Replace("Maqams", "makame"));
        }

        private static string InAlbanian(string name)
        {
            Match parts = Parts.Match(name);
            Surah surah = Quran.FindSurah(parts.Groups[1].Value);
            string verses = parts.Groups[2].Value;
            return surah == null ? name : verses.Length == 0 ? surah.Albanian : $"{surah.Albanian} ({verses})";
        }

        private void Set<T>(ref T field, T value, string name)
        {
            if (Equals(field, value)) return;
            field = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        private sealed class Words
        {
            public Words(string name, string detail)
            {
                Name = name;
                Detail = detail;
            }

            public string Name { get; }
            public string Detail { get; }
        }
    }
}
