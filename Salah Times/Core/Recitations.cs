using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Threading.Tasks;

namespace SalahTimes.Core
{
    internal enum RecitationSort { Surah, Reciter, Length }

    internal enum RepeatMode { Off, All, One }

    /// <summary>What the recitations section remembers between starts.</summary>
    [DataContract]
    internal sealed class RecitationSettings
    {
        private static readonly string FilePath = Folders.File("recitations.json");

        [DataMember(Name = "sort")] public RecitationSort Sort;
        [DataMember(Name = "reversed")] public bool Reversed;
        [DataMember(Name = "favorites")] public List<string> Favorites;
        [DataMember(Name = "downloads")] public List<string> Downloads; // the ones that are not finished
        [DataMember(Name = "last")] public string Last;
        [DataMember(Name = "lastSeconds")] public double LastSeconds;
        [DataMember(Name = "volume")] public double Volume;
        [DataMember(Name = "speed")] public double Speed;
        [DataMember(Name = "shuffle")] public bool Shuffle;
        [DataMember(Name = "repeat")] public RepeatMode Repeat;

        private RecitationSettings() => SetDefaults(default);

        public static RecitationSettings Load() => Json.Load<RecitationSettings>(FilePath) ?? new RecitationSettings();

        public void Save() => Json.SaveSafely(FilePath, this);

        [OnDeserializing]
        private void SetDefaults(StreamingContext context)
        {
            Favorites = new List<string>();
            Downloads = new List<string>();
            Volume = 0.8;
            Speed = 1;
        }
    }

    /// <summary>
    /// The list of all recitations. It is kept on this computer, so it is there at once and without internet,
    /// and compared with the one online when the section is opened.
    /// </summary>
    internal sealed class Recitations
    {
        private static readonly TimeSpan Fresh = TimeSpan.FromMinutes(30);

        private readonly Dictionary<string, PickedRecitation> known = new Dictionary<string, PickedRecitation>();
        private DateTime asked;

        public Recitations(RecitationSettings settings)
        {
            Settings = settings;
            Surahs = new SurahLibrary(settings);
        }

        /// <summary>The list came, changed or could not be loaded.</summary>
        public event Action Changed;

        public RecitationSettings Settings { get; }

        /// <summary>The hand-picked ones.</summary>
        public Recitation[] Items { get; private set; } = new Recitation[0];

        /// <summary>Whole surahs by the reciters, which come from somewhere else.</summary>
        public SurahLibrary Surahs { get; }

        public bool Loading { get; private set; }

        private static string ListPath => Path.Combine(Cloud.Folder, "list.json");

        /// <summary>Shows what is there and then looks online, but not again and again.</summary>
        public async void Open(bool now = false)
        {
            if (Loading || (!now && Items.Length > 0 && DateTime.UtcNow - asked < Fresh)) return;
            Loading = true;
            if (Items.Length == 0)
            {
                Take(await Task.Run(() => Json.Load<RecitationList>(ListPath)));
                Changed?.Invoke();
            }

            byte[] data = await Task.Run(() => Cloud.Read("list.json"));
            RecitationList list = Parse(data);
            bool came = Take(list);
            Loading = false;
            if (came) asked = DateTime.UtcNow;
            Changed?.Invoke();
            if (came) await Task.Run(() => Keep(data, list));
        }

        /// <summary>Shows the names in the language that was just chosen.</summary>
        public void Rename()
        {
            foreach (Recitation item in Items.Concat(Surahs.Known)) item.Rename();
        }

        public void SetFavorite(Recitation item, bool value)
        {
            item.Favorite = value;
            Settings.Favorites.Remove(item.Id);
            if (value) Settings.Favorites.Add(item.Id);
            Settings.Save();
        }

        public static IEnumerable<Recitation> Sorted(IEnumerable<Recitation> items, RecitationSort sort, bool reversed)
        {
            IOrderedEnumerable<Recitation> Start<TKey>(Func<Recitation, TKey> key) =>
                reversed ? items.OrderByDescending(key) : items.OrderBy(key);

            switch (sort)
            {
                case RecitationSort.Reciter: return Start(item => item.Reciter).ThenBy(Number).ThenBy(item => item.FirstAyah);
                case RecitationSort.Length: return Start(item => item.Length);
                default: return Start(Number).ThenBy(item => item.FirstAyah).ThenBy(item => item.Reciter);
            }
        }

        // One that goes through many surahs comes after the others.
        private static int Number(Recitation item) => item.Surah?.Number ?? 115;

        /// <summary>The same recitation stays the same object, because it may be playing.</summary>
        private bool Take(RecitationList list)
        {
            if (list?.Recitations == null || list.Recitations.Length == 0 || list.Version != RecitationList.Known) return false;
            Items = list.Recitations.Select<RecitationEntry, Recitation>(entry =>
            {
                if (known.TryGetValue(entry.Name, out PickedRecitation item)) item.Take(entry);
                else known.Add(entry.Name, item = new PickedRecitation(entry));
                item.Favorite = Settings.Favorites.Contains(item.Id);
                return item;
            }).ToArray();
            return true;
        }

        private static RecitationList Parse(byte[] data)
        {
            if (data == null) return null;
            try
            {
                using (var stream = new MemoryStream(data)) return Json.Read<RecitationList>(stream);
            }
            catch (SerializationException)
            {
                return null;
            }
        }

        /// <summary>Saves the list for the next time, and removes the sound of what is not in it any more.</summary>
        private static void Keep(byte[] data, RecitationList list)
        {
            try
            {
                Directory.CreateDirectory(Cloud.Folder);
                File.WriteAllBytes(ListPath, data);
                var audio = new DirectoryInfo(Path.Combine(Cloud.Folder, "audio"));
                if (!audio.Exists) return;
                var wanted = new HashSet<string>(list.Recitations.Select(entry => entry.Hash));
                foreach (FileInfo file in audio.GetFiles().Where(file => !wanted.Contains(file.Name.Split('.')[0]))) file.Delete();
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                // It is tried again the next time.
            }
        }

        [DataContract]
        private sealed class RecitationList
        {
            /// <summary>Another number would mean that this version of the app cannot read it.</summary>
            public const int Known = 1;

            [DataMember(Name = "version")] public int Version { get; private set; }
            [DataMember(Name = "recitations")] public RecitationEntry[] Recitations { get; private set; }
        }
    }
}
