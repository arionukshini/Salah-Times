using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace SalahTimes.Core
{
    /// <summary>What is shown under a verse.</summary>
    [DataContract]
    internal sealed class VerseTexts
    {
        [DataMember(Name = "ayah")] public int Ayah { get; set; }
        [DataMember(Name = "transliteration")] public string Transliteration { get; set; }
        [DataMember(Name = "english")] public string English { get; set; }
        [DataMember(Name = "albanian")] public string Albanian { get; set; }
    }

    /// <summary>One translation on Quran.com.</summary>
    internal sealed class Translation
    {
        private Translation(int id, string name)
        {
            Id = id;
            Name = name;
        }

        public int Id { get; }
        public string Name { get; }

        // "The Clear Quran" (131) is not among them: its publisher only allows it with a written consent, and Quran.com
        // does not give it to apps. Our server already knows its number, so with a consent it only has to be added here.
        public static readonly Translation[] English =
        {
            new Translation(20, "Saheeh International"),
            new Translation(85, "Abdel Haleem"),
            new Translation(84, "Taqi Usmani")
        };

        public static readonly Translation[] Albanian =
        {
            new Translation(89, "Sherif Ahmeti"),
            new Translation(88, "Hasan Nahi")
        };

        public static Translation Of(Translation[] all, int id) => all.FirstOrDefault(item => item.Id == id) ?? all[0];
    }

    /// <summary>
    /// The transliteration and the translations from Quran.com, fifty verses at a time. Quran.com allows to keep them
    /// for a week: a day on our server, and the rest here. So a surah that was opened also works without internet.
    /// </summary>
    internal static class Translations
    {
        private const int AtOnce = 50; // what the server gives
        private static readonly TimeSpan Fresh = TimeSpan.FromDays(6);
        private static readonly TimeSpan Young = TimeSpan.FromDays(2); // not worth asking again
        private static readonly string Folder = Folders.File("Quran");
        private static readonly Dictionary<string, Task<VerseTexts[]>> parts = new Dictionary<string, Task<VerseTexts[]>>();
        private static bool cleaned;

        /// <summary>Null when there is no internet and it was not read in the last week. Called from the window's thread.</summary>
        public static async Task<VerseTexts> For(Verse verse)
        {
            VerseTexts[] texts = await Part(verse);
            return texts?.FirstOrDefault(item => item.Ayah == verse.Ayah);
        }

        /// <summary>Gets it early, so it is there when the reading arrives at it.</summary>
        public static void Prepare(Verse verse)
        {
            Task<VerseTexts[]> _ = Part(verse);
        }

        /// <summary>Asks again for the texts of a whole surah, unless they are still young. False without internet.</summary>
        public static Task<bool> Renew(Surah surah)
        {
            int english = Translation.Of(Translation.English, ReaderSettings.Current.EnglishBy).Id;
            int albanian = Translation.Of(Translation.Albanian, ReaderSettings.Current.AlbanianBy).Id;
            return Task.Run(() =>
            {
                CleanUp();
                for (int page = 1; page <= (surah.Ayahs - 1) / AtOnce + 1; page++)
                {
                    string path = PathOf(surah.Number, page, english, albanian);
                    if (DateTime.UtcNow - File.GetLastWriteTimeUtc(path) < Young) continue;
                    if (Request(path, surah.Number, page, english, albanian) == null) return false;
                }
                return true;
            });
        }

        private static async Task<VerseTexts[]> Part(Verse verse)
        {
            int english = Translation.Of(Translation.English, ReaderSettings.Current.EnglishBy).Id;
            int albanian = Translation.Of(Translation.Albanian, ReaderSettings.Current.AlbanianBy).Id;
            int surah = verse.Surah.Number, page = (verse.Ayah - 1) / AtOnce + 1;
            string key = PathOf(surah, page, english, albanian);
            if (!parts.TryGetValue(key, out Task<VerseTexts[]> part))
            {
                parts.Add(key, part = Task.Run(() => Load(key, surah, page, english, albanian)));
            }
            VerseTexts[] texts = await part;
            if (texts == null) parts.Remove(key); // to try again the next time
            return texts;
        }

        private static VerseTexts[] Load(string path, int surah, int page, int english, int albanian)
        {
            CleanUp();
            return (IsOld(path) ? null : Json.Load<VerseTexts[]>(path)) ?? Request(path, surah, page, english, albanian);
        }

        private static VerseTexts[] Request(string path, int surah, int page, int english, int albanian)
        {
            Answer answer = Cloud.Read<Answer>($"{Cloud.Quran}v4/verses/by_chapter/{surah}?translations={english},{albanian}&page={page}");
            if (answer?.Verses == null || answer.Verses.Length == 0) return null;
            VerseTexts[] texts = answer.Verses.Select(verse => new VerseTexts
            {
                Ayah = verse.Number,
                Transliteration = Readable((verse.Words ?? new Word[0]).Where(word => word.Kind == "word").Select(word => word.Transliteration?.Text)),
                English = Plain(verse.By(english)),
                Albanian = Plain(verse.By(albanian))
            }).ToArray();
            Json.Save(path, texts);
            return texts;
        }

        /// <summary>Removes what is too old.</summary>
        private static void CleanUp()
        {
            lock (parts)
            {
                if (cleaned) return;
                cleaned = true;
            }
            try
            {
                if (!Directory.Exists(Folder)) return;
                foreach (string path in Directory.GetFiles(Folder).Where(IsOld)) File.Delete(path);
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                // It is tried again the next time.
            }
        }

        private static string PathOf(int surah, int page, int english, int albanian) => Path.Combine(Folder, $"{surah:000}-{page}-{english}-{albanian}.json");

        private static bool IsOld(string path) => DateTime.UtcNow - File.GetLastWriteTimeUtc(path) >= Fresh;

        /// <summary>
        /// After a vowel the ' is a letter, like in "yu'minūna". After any other letter it only says that
        /// no vowel follows, and "bis'mi" is easier to read as "bismi".
        /// </summary>
        private static string Readable(IEnumerable<string> words) =>
            Regex.Replace(string.Join(" ", words.Where(word => !string.IsNullOrEmpty(word))), "(?<![aiuāīū])'", "");

        /// <summary>Without the numbers of the footnotes, which are not shown.</summary>
        private static string Plain(string text)
        {
            if (text == null) return "";
            text = Regex.Replace(text, "<sup.*?</sup>", "");
            text = WebUtility.HtmlDecode(Regex.Replace(text, "<[^>]+>", ""));
            return Regex.Replace(text, @"\s+", " ").Trim(' ', '\uFEFF');
        }

        [DataContract]
        private sealed class Answer
        {
            [DataMember(Name = "verses")] public Item[] Verses { get; private set; }
        }

        [DataContract]
        private sealed class Item
        {
            [DataMember(Name = "verse_number")] public int Number { get; private set; }
            [DataMember(Name = "words")] public Word[] Words { get; private set; }
            [DataMember(Name = "translations")] public Entry[] Translations { get; private set; }

            public string By(int id) => Translations?.FirstOrDefault(entry => entry.Id == id)?.Text;
        }

        [DataContract]
        private sealed class Word
        {
            [DataMember(Name = "char_type_name")] public string Kind { get; private set; }
            [DataMember(Name = "transliteration")] public Entry Transliteration { get; private set; }
        }

        [DataContract]
        private sealed class Entry
        {
            [DataMember(Name = "resource_id")] public int Id { get; private set; }
            [DataMember(Name = "text")] public string Text { get; private set; }
        }
    }
}
