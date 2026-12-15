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
        private static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Salah Times", "recitations.json");

        [DataMember(Name = "folder")] public string Folder;
        [DataMember(Name = "sort")] public RecitationSort Sort;
        [DataMember(Name = "reversed")] public bool Reversed;
        [DataMember(Name = "favorites")] public List<string> Favorites;
        [DataMember(Name = "last")] public string Last;
        [DataMember(Name = "lastSeconds")] public double LastSeconds;
        [DataMember(Name = "volume")] public double Volume;
        [DataMember(Name = "speed")] public double Speed;
        [DataMember(Name = "shuffle")] public bool Shuffle;
        [DataMember(Name = "repeat")] public RepeatMode Repeat;

        private RecitationSettings() => SetDefaults(default);

        public static RecitationSettings Load() => Json.Load<RecitationSettings>(FilePath) ?? new RecitationSettings();

        public void Save() => Json.Save(FilePath, this);

        [OnDeserializing]
        private void SetDefaults(StreamingContext context)
        {
            Favorites = new List<string>();
            Volume = 0.8;
            Speed = 1;
        }
    }

    /// <summary>All recordings in one place. They come from a folder until they are hosted somewhere.</summary>
    internal sealed class Recitations
    {
        private Task<Recitation[]> loading;

        public Recitations(RecitationSettings settings) => Settings = settings;

        public RecitationSettings Settings { get; }

        public bool FolderFound => !string.IsNullOrEmpty(Settings.Folder) && Directory.Exists(Settings.Folder);

        public Task<Recitation[]> Items => loading ?? (loading = Task.Run(() => Read()));

        /// <summary>Looks at the folder again the next time the recitations are needed.</summary>
        public void Forget() => loading = null;

        /// <summary>Shows the names in the language that was just chosen.</summary>
        public void Rename()
        {
            if (loading?.Status != TaskStatus.RanToCompletion) return;
            foreach (Recitation item in loading.Result) item.Rename();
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

        private Recitation[] Read()
        {
            if (!FolderFound) return new Recitation[0];
            var items = new List<Recitation>();
            try
            {
                foreach (string path in Directory.EnumerateFiles(Settings.Folder, "*.mp3", SearchOption.TopDirectoryOnly))
                {
                    try
                    {
                        Recitation item = Recitation.Read(path);
                        item.Favorite = Settings.Favorites.Contains(item.Id);
                        items.Add(item);
                    }
                    catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
                    {
                        // One broken file should not hide the others.
                    }
                }
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                // The drive was taken out while it was being read.
            }
            return items.ToArray();
        }
    }
}
