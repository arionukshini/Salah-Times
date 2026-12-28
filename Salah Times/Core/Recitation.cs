using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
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

    /// <summary>One recording: what is recited in it, by whom, and where the sound is.</summary>
    public abstract class Recitation : INotifyPropertyChanged
    {
        private ImageSource thumb;
        private DownloadState download;
        private double progress;
        private bool current;
        private bool playing;
        private bool favorite;

        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>Favorites, downloads and the last one heard are remembered by it.</summary>
        public abstract string Id { get; }

        public abstract string Name { get; }
        public virtual string Detail => "";
        public abstract string Reciter { get; }
        public string Arabic => Surah?.Arabic ?? "القرآن الكريم";

        /// <summary>The second line in a list.</summary>
        public virtual string Note => Reciter;

        /// <summary>Written on the picture, for those that all have the same one.</summary>
        public virtual string Mark => "";

        /// <summary>Who has to be named next to the reciter.</summary>
        public virtual string Credit => "";

        /// <summary>The first surah in it, or null when it goes through many.</summary>
        public Surah Surah { get; protected set; }

        public int FirstAyah { get; protected set; }

        /// <summary>Zero while nobody knows it.</summary>
        public abstract TimeSpan Length { get; }

        public string LengthText => Length > TimeSpan.Zero ? Clock(Length) : "";
        public string FullName => Detail.Length == 0 ? Name : $"{Name} ({Detail})";

        /// <summary>How loud each part of it is, from 0 to 1. Null when that is not known.</summary>
        public float[] Levels { get; protected set; }

        /// <summary>Everything the search looks through.</summary>
        internal string SearchText { get; set; }

        /// <summary>How big the file is, or about how big when it has no hash.</summary>
        internal abstract long Bytes { get; }

        /// <summary>To check a download. Null for files from others, which come without one.</summary>
        internal virtual string Hash => null;

        /// <summary>Where the sound is on the internet. Null until it was asked for, see <see cref="Find"/>.</summary>
        internal abstract string Audio { get; }

        /// <summary>Null when it has no cover of its own.</summary>
        internal virtual string Cover => null;

        /// <summary>Where it is once it is downloaded.</summary>
        internal abstract string SavedPath { get; }

        internal Uri Source => Download == DownloadState.Saved ? new Uri(SavedPath) : Audio == null ? null : Cloud.Link(Audio);

        public ImageSource Thumb { get => thumb; protected set => Set(ref thumb, value, nameof(Thumb)); }
        public DownloadState Download { get => download; internal set => Set(ref download, value, nameof(Download)); }

        /// <summary>How much of it is downloaded, from 0 to 1.</summary>
        public double Progress { get => progress; internal set => Set(ref progress, value, nameof(Progress)); }

        public bool Current { get => current; internal set => Set(ref current, value, nameof(Current)); }
        public bool Playing { get => playing; internal set => Set(ref playing, value, nameof(Playing)); }
        public bool Favorite { get => favorite; internal set => Set(ref favorite, value, nameof(Favorite)); }

        internal static string Clock(TimeSpan time) =>
            time.TotalHours >= 1 ? $"{(int)time.TotalHours}:{time:mm\\:ss}" : $"{time.Minutes}:{time:ss}";

        /// <summary>The names are in another language now.</summary>
        internal void Rename() => Tell(null);

        /// <summary>Makes sure that <see cref="Audio"/> is known. False without internet.</summary>
        internal virtual Task<bool> Find() => Task.FromResult(true);

        /// <summary>The player has opened it and knows how long it really is.</summary>
        internal virtual void Learn(TimeSpan length) { }

        /// <summary>Reads the small picture for the list. Runs in the background.</summary>
        internal virtual void LoadThumb() => Thumb = Covers.Thumb(Cover);

        protected void Tell(string property) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));

        private void Set<T>(ref T field, T value, string name)
        {
            if (Equals(field, value)) return;
            field = value;
            Tell(name);
        }
    }

    /// <summary>One of the hand-picked recordings: which surah and verses, or parts of many.</summary>
    public sealed class PickedRecitation : Recitation
    {
        private static readonly Regex Parts = new Regex(@"^(?:Surah )?(.+?)(?: \(([^()]+)\))?$");

        private RecitationEntry entry;
        private Words albanian;
        private Words english;

        internal PickedRecitation(RecitationEntry entry) => Take(entry);

        /// <summary>The name of the original file.</summary>
        public override string Id => entry.Name;

        public override string Name => Shown.Name;
        public override string Detail => Shown.Detail;
        public override string Reciter => IsKnown ? entry.Reciter : Texts.Current.EnglishQuran ? "Unknown Qari" : "Recitues i panjohur";
        public override TimeSpan Length => TimeSpan.FromSeconds(entry.Seconds);

        internal override long Bytes => entry.Bytes;
        internal override string Hash => entry.Hash;
        internal override string Audio => entry.Audio;
        internal override string Cover => entry.Cover;
        internal override string SavedPath => Path.Combine(Cloud.Folder, "audio", entry.Hash + ".mp3");

        private bool IsKnown => entry.Reciter != "Unknown Qari";
        private Words Shown => Texts.Current.EnglishQuran ? english : albanian;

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
