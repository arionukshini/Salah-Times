using System;
using System.Globalization;
using System.Linq;
using System.Runtime.Serialization;
using System.Text;

namespace SalahTimes.Core
{
    [DataContract]
    public sealed class Surah
    {
        [DataMember(Name = "number")] public int Number { get; private set; }
        [DataMember(Name = "name")] public string Albanian { get; private set; }
        [DataMember(Name = "english")] public string English { get; private set; }
        [DataMember(Name = "arabic")] public string Arabic { get; private set; }
        [DataMember(Name = "ayahs")] public int Ayahs { get; private set; }
        [DataMember(Name = "place")] public string Place { get; private set; }

        public string Name => Texts.Current.EnglishQuran ? "Surah " + English : Albanian;

        public string Note => Texts.Say($"{Ayahs} ajete, {Place}", $"{Ayahs} ayahs, {(Place == "Mekë" ? "Mecca" : "Medina")}");
    }

    [DataContract]
    public sealed class Reciter
    {
        [DataMember(Name = "id")] public string Id { get; private set; }
        [DataMember(Name = "name")] private string Albanian { get; set; }
        [DataMember(Name = "english")] private string English { get; set; }
        [DataMember(Name = "country")] private string LocalCountry { get; set; }
        [DataMember(Name = "countryEnglish")] private string EnglishCountry { get; set; }
        [DataMember(Name = "arabic")] public string Arabic { get; private set; }

        /// <summary>His number on Quran.com, or 0 when he is only on its sound server, with this number and folder.</summary>
        [DataMember(Name = "recitation")] internal int Recitation { get; private set; }
        [DataMember(Name = "qari")] internal int Qari { get; private set; }
        [DataMember(Name = "folder")] internal string Folder { get; private set; }

        public string Name => Texts.Current.EnglishQuran ? English : Albanian;

        public string Country => Texts.Say(LocalCountry, EnglishCountry);
    }

    public static class Quran
    {
        public static readonly Surah[] Surahs = Json.Embedded<Surah[]>("surahs.json");
        public static readonly Reciter[] Reciters = Json.Embedded<Reciter[]>("reciters.json");

        /// <summary>"El-Fet'h" and "elfeth" are the same when searching.</summary>
        internal static string Plain(string text) => new string(text.Normalize(NormalizationForm.FormD)
            .Where(letter => char.IsLetterOrDigit(letter) && CharUnicodeInfo.GetUnicodeCategory(letter) != UnicodeCategory.NonSpacingMark)
            .Select(char.ToLowerInvariant).ToArray());

        internal static Surah FindSurah(string english) => Surahs.FirstOrDefault(surah => Plain(surah.English) == Plain(english));
    }
}
