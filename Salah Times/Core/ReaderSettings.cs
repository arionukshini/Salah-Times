using System;
using System.Runtime.Serialization;

namespace SalahTimes.Core
{
    /// <summary>How the Quran and the duas are shown, and the place where the reading goes on.</summary>
    [DataContract]
    internal sealed class ReaderSettings
    {
        /// <summary>The size of the texts below a verse. Other places compare theirs with it.</summary>
        public const double UsualText = 18;

        private static readonly string FilePath = Folders.File("reader.json");
        private static ReaderSettings current;

        [DataMember(Name = "transliteration")] public bool Transliteration;
        [DataMember(Name = "english")] public bool English;
        [DataMember(Name = "albanian")] public bool Albanian;
        [DataMember(Name = "englishBy")] public int EnglishBy; // the number of the translation on Quran.com
        [DataMember(Name = "albanianBy")] public int AlbanianBy;
        [DataMember(Name = "reciter")] public int Reciter; // the number of the recitation on Quran.com
        [DataMember(Name = "goOn")] public bool AutoNext; // or else it waits for the button after each verse
        [DataMember(Name = "playOnNext")] public bool PlayOnNext; // while listening, the button also plays
        [DataMember(Name = "goal")] public int Goal; // verses a day
        [DataMember(Name = "arabicSize")] public double ArabicSize;
        [DataMember(Name = "transliterationSize")] public double TransliterationSize;
        [DataMember(Name = "translationSize")] public double TranslationSize;
        [DataMember(Name = "surah")] public int Surah;
        [DataMember(Name = "ayah")] public int Ayah;

        private ReaderSettings() => SetDefaults(default);

        /// <summary>One of them was changed by the user.</summary>
        public event Action Changed;

        public static ReaderSettings Current => current ?? (current = Json.Load<ReaderSettings>(FilePath) ?? new ReaderSettings());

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
            Transliteration = true;
            English = true;
            Albanian = true;
            EnglishBy = 20;
            AlbanianBy = 89;
            Reciter = 7;
            PlayOnNext = true;
            Goal = 10;
            ArabicSize = 36;
            TransliterationSize = UsualText;
            TranslationSize = UsualText;
            Surah = 1;
            Ayah = 1;
        }
    }
}
