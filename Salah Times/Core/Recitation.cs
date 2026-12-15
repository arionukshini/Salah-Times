using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using System.Windows.Media;

namespace SalahTimes.Core
{
    public enum DownloadState { None, Waiting, Loading, Saved }

    /// <summary>What list.json says about one recitation. Made by tools/prepare_recitations.py.</summary>
    [DataContract]
    internal sealed class RecitationEntry
    {
        [DataMember(Name = "name")] public string Name { get; private set; }
        [DataMember(Name = "title")] public string Title { get; private set; }
        [DataMember(Name = "reciter")] public string Reciter { get; private set; }
        [DataMember(Name = "surah")] public int? Surah { get; private set; }
        [DataMember(Name = "seconds")] public double Seconds { get; private set; }
        [DataMember(Name = "bytes")] public long Bytes { get; private set; }
        [DataMember(Name = "hash")] public string Hash { get; private set; }
        [DataMember(Name = "audio")] public string Audio { get; private set; }
        [DataMember(Name = "cover")] public string Cover { get; private set; }
        [DataMember(Name = "levels")] public int[] Levels { get; private set; }
    }

    /// <summary>One recording: which surah and verses, by whom, and where the sound is.</summary>
    public sealed class Recitation : INotifyPropertyChanged
    {
        private static readonly Regex Parts = new Regex(@"^(?:Surah )?(.+?)(?: \(([^()]+)\))?$");

        private RecitationEntry entry;
        private Words albanian;
        private Words english;
        private ImageSource thumb;
        private DownloadState download;
        private double progress;
        private bool current;
        private bool playing;
        private bool favorite;

        internal Recitation(RecitationEntry entry) => Take(entry);

        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>The name of the original file. Favorites and the last one heard are remembered by it.</summary>
        public string Id => entry.Name;

        public string Name => Shown.Name;
        public string Detail => Shown.Detail;
        public string Reciter => IsKnown ? entry.Reciter : Texts.Current.EnglishQuran ? "Unknown Qari" : "Recitues i panjohur";
        public string Arabic => Surah?.Arabic ?? "القرآن الكريم";

        /// <summary>The first surah in it, or null when it goes through many.</summary>
        public Surah Surah { get; private set; }

        public int FirstAyah { get; private set; }
        public TimeSpan Length => TimeSpan.FromSeconds(entry.Seconds);
        public string LengthText => Clock(Length);
        public string FullName => Detail.Length == 0 ? Name : $"{Name} ({Detail})";

        /// <summary>How loud each part of it is, from 0 to 1.</summary>
        public float[] Levels { get; private set; }

        /// <summary>Everything the search looks through.</summary>
        internal string SearchText { get; private set; }

        internal long Bytes => entry.Bytes;
        internal string Hash => entry.Hash;
        internal string Audio => entry.Audio;
        internal string Cover => entry.Cover;

        /// <summary>Where it is once it is downloaded.</summary>
        internal string SavedPath => Path.Combine(Cloud.Folder, "audio", entry.Hash + ".mp3");

        internal Uri Source => Download == DownloadState.Saved ? new Uri(SavedPath) : Cloud.Link(entry.Audio);

        public ImageSource Thumb { get => thumb; private set => Set(ref thumb, value, nameof(Thumb)); }
        public DownloadState Download { get => download; internal set => Set(ref download, value, nameof(Download)); }

        /// <summary>How much of it is downloaded, from 0 to 1.</summary>
        public double Progress { get => progress; internal set => Set(ref progress, value, nameof(Progress)); }

        public bool Current { get => current; internal set => Set(ref current, value, nameof(Current)); }
        public bool Playing { get => playing; internal set => Set(ref playing, value, nameof(Playing)); }
        public bool Favorite { get => favorite; internal set => Set(ref favorite, value, nameof(Favorite)); }

        private bool IsKnown => entry.Reciter != "Unknown Qari";
        private Words Shown => Texts.Current.EnglishQuran ? english : albanian;

        internal static string Clock(TimeSpan time) =>
            time.TotalHours >= 1 ? $"{(int)time.TotalHours}:{time:mm\\:ss}" : $"{time.Minutes}:{time:ss}";

        /// <summary>What the newest list says about it.</summary>
        internal void Take(RecitationEntry newest)
        {
            bool sameFile = entry?.Hash == newest.Hash;
            entry = newest;
            Surah = entry.Surah is int number ? Quran.Surahs.ElementAtOrDefault(number - 1) : null;
            Levels = entry.Levels.Select(level => level / 100f).ToArray();
            Describe(entry.Title);
            SearchText = Quran.Plain($"{entry.Title} {albanian.Name} {entry.Reciter}");
            if (!sameFile) Download = IsSaved() ? DownloadState.Saved : DownloadState.None;
            Rename();
        }

        /// <summary>The names are in another language now.</summary>
        internal void Rename() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(null));

        /// <summary>Reads the small picture for the list. Runs in the background.</summary>
        internal void LoadThumb() => Thumb = Covers.Thumb(Cover);

        private bool IsSaved()
        {
            var file = new FileInfo(SavedPath);
            return file.Exists && file.Length == Bytes;
        }

        /// <summary>The titles are in English, "Surah Al-Ahzab (63-73)". In Albanian that is "El-Ahzab (63–73)".</summary>
        private void Describe(string title)
        {
            title = Regex.Replace(title, @"(?<=\d)-(?=\d)", "–");
            FirstAyah = 0;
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
