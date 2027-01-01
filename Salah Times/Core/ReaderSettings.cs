using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace SalahTimes.Core
{
    /// <summary>One of the choices that are the same on all devices, and when it was made: the newest one wins.</summary>
    [DataContract]
    internal sealed class Stamp
    {
        [DataMember(Name = "value")] public string Value;
        [DataMember(Name = "at")] public long At; // ms since 1970, or 0 when it was never changed
    }

    /// <summary>How the Quran and the duas are shown, and the place where the reading goes on.</summary>
    [DataContract]
    internal sealed class ReaderSettings
    {
        /// <summary>The size of the texts below a verse. Other places compare theirs with it.</summary>
        public const double UsualText = 18;

        public const int MostTranslations = 2;

        public const int MostShortcuts = 16;

        /// <summary>What many read every week or every night.</summary>
        public static readonly string[] UsualShortcuts = { "67:1", "73:1", "56:1", "55:1", "36:1", "2:255", "18:1", "32:1" };

        private static readonly string FilePath = Folders.File("reader.json");
        private static ReaderSettings current;

        [DataMember(Name = "goal")] public int Goal; // verses a day
        [DataMember(Name = "hideHasanat")] public bool HideHasanat;
        [DataMember(Name = "theme")] public int Theme; // the colors of the reader, see ReaderTheme

        [DataMember(Name = "transliteration")] public bool Transliteration;
        [DataMember(Name = "translation")] public bool Translation;
        [DataMember(Name = "translations")] public List<int> Translations; // their numbers on Quran.com, the first one on top

        [DataMember(Name = "reciter")] public int Reciter; // see VerseReciter
        [DataMember(Name = "speed")] public double Speed;
        [DataMember(Name = "playOnNext")] public bool PlayOnNext; // the button for the next verse also plays it, once the user began to listen
        [DataMember(Name = "goOn")] public bool AutoNext; // or else it waits for the button after each verse

        [DataMember(Name = "arabicSize")] public double ArabicSize;
        [DataMember(Name = "transliterationSize")] public double TransliterationSize;
        [DataMember(Name = "transliterationBold")] public bool TransliterationBold;
        [DataMember(Name = "translationSize")] public double TranslationSize;
        [DataMember(Name = "translationBold")] public bool TranslationBold;

        // The main recitation, from the first verse to the last. Reading something else does not move it.
        [DataMember(Name = "surah")] public int Surah;
        [DataMember(Name = "ayah")] public int Ayah;
        [DataMember(Name = "bookmarks")] public List<string> Bookmarks; // "16:27", the newest one first

        [DataMember(Name = "shortcuts")] public List<string> Shortcuts; // written the same way, as the user ordered them

        [DataMember(Name = "stamps")] public Dictionary<string, Stamp> Stamps { get; private set; }

        // The first version had a switch and a translator for each of the two languages.
        [DataMember(Name = "english", EmitDefaultValue = false)] private bool? english;
        [DataMember(Name = "englishBy", EmitDefaultValue = false)] private int? englishBy;
        [DataMember(Name = "albanian", EmitDefaultValue = false)] private bool? albanian;
        [DataMember(Name = "albanianBy", EmitDefaultValue = false)] private int? albanianBy;

        private ReaderSettings()
        {
            SetDefaults(default);
            TakeOver(default);
        }

        /// <summary>One of them was changed by the user.</summary>
        public event Action Changed;

        public static ReaderSettings Current => current ?? (current = Json.Load<ReaderSettings>(FilePath) ?? new ReaderSettings());

        /// <summary>Where the main recitation goes on.</summary>
        public Verse Place
        {
            get => QuranText.Find(Surah, Ayah);
            set
            {
                Surah = value.Surah.Number;
                Ayah = value.Ayah;
            }
        }

        public void Save()
        {
            bool changed = false;
            foreach (KeyValuePair<string, string> item in Shared().Where(item => item.Value != Stamps[item.Key].Value))
            {
                Stamps[item.Key] = new Stamp { Value = item.Value, At = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() };
                changed = true;
            }
            Json.SaveSafely(FilePath, this);
            if (changed) DeviceSync.Current.Soon();
        }

        /// <summary>Takes what was changed on another device after it was changed here. False when there is nothing.</summary>
        public bool Take(Dictionary<string, Stamp> newest)
        {
            bool changed = false;
            foreach (KeyValuePair<string, Stamp> item in newest)
            {
                if (item.Value?.Value == null || !Stamps.TryGetValue(item.Key, out Stamp own)) continue;
                // It is the one from here. The server knows the real time better than a clock that is ahead.
                if (own.Value == item.Value.Value) own.At = item.Value.At;
                if (own.At >= item.Value.At) continue;
                string value = item.Value.Value;
                List<string> marks = value.Split(',').Where(mark => QuranText.Find(mark) != null).ToList();
                switch (item.Key)
                {
                    case "place" when marks.Count == 1: Place = QuranText.Find(value); break;
                    case "goal" when int.TryParse(value, out int goal) && goal > 0: Goal = goal; break;
                    case "bookmarks": Bookmarks = marks; break;
                    case "shortcuts": Shortcuts = marks; break;
                    default: continue;
                }
                Stamps[item.Key] = new Stamp { Value = Shared()[item.Key], At = item.Value.At };
                changed = true;
            }
            if (changed) Apply();
            return changed;
        }

        /// <summary>What is kept the same on all devices, as it is sent.</summary>
        private Dictionary<string, string> Shared() => new Dictionary<string, string>
        {
            { "place", $"{Surah}:{Ayah}" },
            { "goal", Goal.ToString() },
            { "bookmarks", string.Join(",", Bookmarks) },
            { "shortcuts", string.Join(",", Shortcuts) }
        };

        /// <summary>Saves it and tells the pages that show it.</summary>
        public void Apply()
        {
            Save();
            Changed?.Invoke();
        }

        [OnDeserializing]
        private void SetDefaults(StreamingContext context)
        {
            Goal = 10;
            Transliteration = true;
            Translation = true;
            Reciter = 7;
            Speed = 1;
            PlayOnNext = true;
            ArabicSize = 36;
            TransliterationSize = UsualText;
            TranslationSize = UsualText;
            Surah = 1;
            Ayah = 1;
        }

        [OnDeserialized]
        private void TakeOver(StreamingContext context)
        {
            Bookmarks = Bookmarks ?? new List<string>();
            Shortcuts = Shortcuts ?? new List<string>(UsualShortcuts);
            if (Translations == null)
            {
                Translations = new List<int>();
                if (english != false) Translations.Add(englishBy ?? 20);
                if (albanian == true) Translations.Add(albanianBy ?? 89);
            }
            english = albanian = null;
            englishBy = albanianBy = null;
            if (Speed < 0.5 || Speed > 2) Speed = 1;
            if (Goal < 1) Goal = 10;
            if (Stamps != null)
            {
                // Each one has to be there, also when the file is a little damaged.
                foreach (KeyValuePair<string, string> item in Shared())
                {
                    if (!Stamps.TryGetValue(item.Key, out Stamp stamp) || stamp == null) Stamps[item.Key] = new Stamp { Value = item.Value };
                }
                return;
            }
            // Before there was a sync nobody wrote down when it was. So it counts more than the usual, and less than anything newer.
            string[] usual = { "1:1", "10", "", string.Join(",", UsualShortcuts) };
            Stamps = Shared().Select((item, index) => (item, index)).ToDictionary(pair => pair.item.Key, pair => new Stamp { Value = pair.item.Value, At = pair.item.Value == usual[pair.index] ? 0 : 1 });
        }
    }
}
