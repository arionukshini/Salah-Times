using System;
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
            ["entering-home"] = "b",
            ["strong-wind"] = "b"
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
        [DataMember(Name = "hadith")] private string Place { get; set; } // the number, or the verse
        [DataMember(Name = "also")] private string Also { get; set; } // a second category it belongs to
        [DataMember(Name = "steps")] private DuaStep[] Steps { get; set; }
        [DataMember(Name = "words")] private string Words { get; set; } // what else people look for

        private string searchName;
        private string searchText;

        public string Name => Texts.Say(Albanian, English);
        public string Meaning => Texts.Say(AlbanianMeaning, EnglishMeaning);

        /// <summary>When it is said, or what the hadith promises for it. Empty when there is nothing to add.</summary>
        public string When => Texts.Say(AlbanianWhen, EnglishWhen) ?? "";

        /// <summary>How many times it is said each time. One with parts, like the tasbih, has the sum of them.</summary>
        public int Count => Steps?.Sum(step => step.Times) ?? Math.Max(1, Said);

        private bool IsFromQuran => Book == "quran";

        public string Source => $"{(IsFromQuran ? Texts.Say("Kurani", "Quran") : Book == "muslim" ? "Sahih Muslim" : Book == "abudawud" ? "Sunan Abi Dawud" : "Sahih al-Bukhari")} {Place}";

        public string Site => IsFromQuran ? "quran.com" : "sunnah.com";

        public string Link => IsFromQuran ? $"https://quran.com/{Place.Replace(':', '/')}"
            : $"https://sunnah.com/{Book}:{Place}{(Versions.TryGetValue(Id, out string version) ? version : "")}";

        public bool IsIn(string category) => Category == category || Also == category;

        /// <summary>How far the counting is: "12 / 100", or "Alhamdu lillah  12 / 33" when it has parts.</summary>
        public string Progress(int said)
        {
            if (Steps == null) return $"{said} / {Count}";
            DuaStep now = Steps[0];
            foreach (DuaStep step in Steps)
            {
                now = step;
                if (said < step.Times) break;
                if (step != Steps[Steps.Length - 1]) said -= step.Times;
            }
            return $"{now.Text}  {said} / {now.Times}";
        }

        /// <summary>0 when a word is missing, 2 when all of them are in the name, and 1 when they are somewhere else.</summary>
        public int Fits(string[] words)
        {
            searchName = searchName ?? Quran.Plain(Albanian + English);
            searchText = searchText ?? searchName + Quran.Plain(Transliteration + AlbanianMeaning + EnglishMeaning + AlbanianWhen + EnglishWhen + Words + Arabic + Book + Place);
            return words.All(searchName.Contains) ? 2 : words.All(searchText.Contains) ? 1 : 0;
        }
    }

    /// <summary>One part of a dua that is counted in parts: 33 times Subhanallah.</summary>
    [DataContract]
    internal sealed class DuaStep
    {
        [DataMember(Name = "times")] public int Times { get; private set; }
        [DataMember(Name = "text")] public string Text { get; private set; }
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

        public Dua[] Duas => Core.Duas.All.Where(dua => dua.IsIn(Id)).ToArray();
    }

    /// <summary>The duas that are built into the app, all from hadiths that are sahih and from the Quran. See tools/check_duas.py.</summary>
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
            new DuaCategory("life", "Gjatë ditës", "Through the day", "اليوم", "IconDoor", 9),
            new DuaCategory("hardship", "Në vështirësi", "In hard times", "الشدة", "IconShelter", 4),
            new DuaCategory("quran", "Nga Kurani", "From the Quran", "القرآن", "IconQuran", 8)
        };

        private static readonly Dictionary<string, Dua> ById = All.ToDictionary(dua => dua.Id);

        /// <summary>Those that have all the words that were typed, first the ones with them in the name.</summary>
        public static IEnumerable<Dua> Search(string typed)
        {
            string[] words = typed.Split(' ').Select(Quran.Plain).Where(word => word.Length > 0).ToArray();
            return words.Length == 0 ? Enumerable.Empty<Dua>() : All.Where(dua => dua.Fits(words) > 0).OrderByDescending(dua => dua.Fits(words));
        }

        /// <summary>Null when this version does not know it.</summary>
        public static Dua Find(string id) => id != null && ById.TryGetValue(id, out Dua dua) ? dua : null;

        [DataContract]
        private sealed class Collection
        {
            [DataMember(Name = "duas")] public Dua[] Items { get; private set; }
        }
    }
}
