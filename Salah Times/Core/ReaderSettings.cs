using System;
using System.Collections.Generic;
using System.Runtime.Serialization;

namespace SalahTimes.Core
{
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
        [DataMember(Name = "playOnNext")] public bool PlayOnNext; // the button for the next verse also plays it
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

        public void Save() => Json.Save(FilePath, this);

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
        }
    }
}
