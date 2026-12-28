using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;

namespace SalahTimes.Core
{
    /// <summary>One dua: the words, what they mean, and the hadith they come from.</summary>
    [DataContract]
    internal sealed class Dua
    {
        // Some hadiths have several versions under one number, and only this one has these words.
        private static readonly Dictionary<string, string> Versions = new Dictionary<string, string>
        {
            ["morning-dominion"] = "b",
            ["evening-dominion"] = "b",
            ["after-wudu"] = "b",
            ["entering-home"] = "b"
        };

        [DataMember(Name = "id")] public string Id { get; private set; }
        [DataMember(Name = "category")] public string Category { get; private set; }
        [DataMember(Name = "name")] private string Albanian { get; set; }
        [DataMember(Name = "english")] private string English { get; set; }
        [DataMember(Name = "arabic")] public string Arabic { get; private set; }
        [DataMember(Name = "transliteration")] public string Transliteration { get; private set; }
        [DataMember(Name = "meaning")] private string AlbanianMeaning { get; set; }
        [DataMember(Name = "meaningEnglish")] private string EnglishMeaning { get; set; }
        [DataMember(Name = "count")] private int Said { get; set; }
        [DataMember(Name = "when")] private string AlbanianWhen { get; set; }
        [DataMember(Name = "whenEnglish")] private string EnglishWhen { get; set; }
        [DataMember(Name = "source")] private string Book { get; set; }
        [DataMember(Name = "hadith")] private string Hadith { get; set; }

        public string Name => Texts.SayDua(Albanian, English);
        public string Meaning => Texts.SayDua(AlbanianMeaning, EnglishMeaning);

        /// <summary>When it is said, or what the hadith promises for it. Empty when there is nothing to add.</summary>
        public string When => Texts.SayDua(AlbanianWhen, EnglishWhen) ?? "";

        /// <summary>How many times it is said each time.</summary>
        public int Count => Said < 1 ? 1 : Said;

        public string Source => $"{(Book == "muslim" ? "Sahih Muslim" : Book == "abudawud" ? "Sunan Abi Dawud" : "Sahih al-Bukhari")} {Hadith}";

        public string Link => $"https://sunnah.com/{Book}:{Hadith}{(Versions.TryGetValue(Id, out string version) ? version : "")}";
    }

    internal sealed class DuaCategory
    {
        private readonly string albanian;
        private readonly string english;

        public DuaCategory(string id, string albanian, string english, string arabic, string icon, int seed)
        {
            Id = id;
            this.albanian = albanian;
            this.english = english;
            Arabic = arabic;
            Icon = icon;
            Seed = seed;
        }

        public string Id { get; }
        public string Name => Texts.Say(albanian, english);
        public string Arabic { get; }
        public string Icon { get; }

        /// <summary>The look of its star pattern.</summary>
        public int Seed { get; }

        public Dua[] Duas => Core.Duas.All.Where(dua => dua.Category == Id).ToArray();
    }

    /// <summary>The duas that are built into the app, all from hadiths that are sahih.</summary>
    internal static class Duas
    {
        public static readonly Dua[] All = Json.Embedded<Collection>("duas.json").Items;

        public static readonly DuaCategory[] Categories =
        {
            new DuaCategory("morning", "Mëngjesi", "Morning", "الصباح", "IconSunrise", 1),
            new DuaCategory("night", "Mbrëmja dhe nata", "Evening and night", "المساء", "IconMoon", 5),
            new DuaCategory("prayer", "Namazi", "Prayer", "الصلاة", "IconMosque", 3),
            new DuaCategory("sleep", "Para gjumit", "Before sleep", "النوم", "IconBed", 7),
            new DuaCategory("dhikr", "Dhikri dhe salavatet", "Dhikr and salawat", "الذكر", "IconDhikr", 2),
            new DuaCategory("life", "Gjatë ditës", "Through the day", "اليوم", "IconDoor", 9)
        };

        private static readonly Dictionary<string, Dua> ById = All.ToDictionary(dua => dua.Id);

        /// <summary>Null when this version does not know it.</summary>
        public static Dua Find(string id) => id != null && ById.TryGetValue(id, out Dua dua) ? dua : null;

        [DataContract]
        private sealed class Collection
        {
            [DataMember(Name = "duas")] public Dua[] Items { get; private set; }
        }
    }
}
