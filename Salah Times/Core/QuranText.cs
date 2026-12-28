using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.Serialization;
using System.Threading.Tasks;

namespace SalahTimes.Core
{
    /// <summary>One verse of the Quran and where it is.</summary>
    internal sealed class Verse
    {
        /// <summary>From 0 to 6235, through the whole Quran.</summary>
        public int Index { get; internal set; }

        public Surah Surah { get; internal set; }
        public int Ayah { get; internal set; }
        public string Arabic { get; internal set; }

        /// <summary>"2:255", as it is saved.</summary>
        public string Mark => $"{Surah.Number}:{Ayah}";

        /// <summary>What is said before the first verse of a surah. Null where it is not, or where it is a verse itself.</summary>
        public string Basmala { get; internal set; }

        public int Juz { get; internal set; }
        public int Page { get; internal set; }

        /// <summary>Verses that come after this one in its surah.</summary>
        public int LeftInSurah => Surah.Ayahs - Ayah;

        /// <summary>Verses that come after this one in its juz.</summary>
        public int LeftInJuz => QuranText.EndOfJuz(Juz) - Index - 1;

        /// <summary>The last one of its page, so the page is read with it.</summary>
        public bool EndsPage => Index + 1 == QuranText.Count || QuranText.At(Index + 1).Page != Page;

        /// <summary>Ten for each letter, as in the hadith in at-Tirmidhi 2910.</summary>
        public int Hasanat => Arabic.Count(IsLetter) * 10;

        // The signs above and below, the small letters and the line that makes a word longer are not letters.
        private static bool IsLetter(char sign) => (sign >= 'ء' && sign <= 'ي' && sign != 'ـ') || sign == 'ٱ';
    }

    /// <summary>
    /// The text of the Quran, which is in the app and needs no internet. It is the one of the Tanzil Project,
    /// packed by tools/build_quran.py and not changed.
    /// </summary>
    internal static class QuranText
    {
        public const int Count = 6236;
        public const int Juzs = 30;

        private static readonly Lazy<Verse[]> Verses = new Lazy<Verse[]>(Read);
        private static readonly Lazy<Parts> Borders = new Lazy<Parts>(() => Json.Embedded<Parts>("quran-parts.json"));

        /// <summary>Reads it in the background. Everything else here waits for that.</summary>
        public static Task Load() => Task.Run(() => Verses.Value);

        public static Verse At(int index) => Verses.Value[Math.Max(0, Math.Min(Count - 1, index))];

        public static Verse Find(int surah, int ayah)
        {
            Surah found = Quran.Surahs[Math.Max(1, Math.Min(Quran.Surahs.Length, surah)) - 1];
            return At(IndexOf(found.Number, Math.Max(1, Math.Min(found.Ayahs, ayah))));
        }

        /// <summary>The verse of a mark like "2:255", or null.</summary>
        public static Verse Find(string mark)
        {
            string[] parts = mark.Split(':');
            return parts.Length == 2 && int.TryParse(parts[0], out int surah) && int.TryParse(parts[1], out int ayah)
                && surah >= 1 && surah <= Quran.Surahs.Length && ayah >= 1 ? Find(surah, ayah) : null;
        }

        public static Verse StartOfJuz(int juz) => Find(Borders.Value.Juzs[juz - 1][0], Borders.Value.Juzs[juz - 1][1]);

        /// <summary>The place of the first verse that is not in it any more.</summary>
        public static int EndOfJuz(int juz) => juz == Juzs ? Count : IndexOf(Borders.Value.Juzs[juz][0], Borders.Value.Juzs[juz][1]);

        private static int IndexOf(int surah, int ayah) => Quran.Surahs.Take(surah - 1).Sum(item => item.Ayahs) + ayah - 1;

        private static Verse[] Read()
        {
            var verses = new Verse[Count];
            int[] juzs = Places(Borders.Value.Juzs), pages = Places(Borders.Value.Pages);
            int index = 0, juz = 0, page = 0;
            using (Stream packed = typeof(QuranText).Assembly.GetManifestResourceStream("quran.txt.gz"))
            using (var reader = new StreamReader(new GZipStream(packed, CompressionMode.Decompress)))
            {
                for (string line; index < Count && (line = reader.ReadLine()) != null; index++)
                {
                    string[] parts = line.Split('|'); // 16|27|...
                    while (juz < juzs.Length && juzs[juz] <= index) juz++;
                    while (page < pages.Length && pages[page] <= index) page++;
                    var verse = new Verse { Index = index, Surah = Quran.Surahs[int.Parse(parts[0]) - 1], Ayah = int.Parse(parts[1]), Arabic = parts[2], Juz = juz, Page = page };
                    if (verse.Ayah == 1 && verse.Surah.Number != 1 && verse.Surah.Number != 9) TakeBasmala(verse);
                    verses[index] = verse;
                }
            }
            return verses;
        }

        /// <summary>The text has it in the same line as the first verse. It is four words long.</summary>
        private static void TakeBasmala(Verse verse)
        {
            int end = -1;
            for (int i = 0; i < 4; i++) end = verse.Arabic.IndexOf(' ', end + 1);
            verse.Basmala = verse.Arabic.Substring(0, end);
            verse.Arabic = verse.Arabic.Substring(end + 1);
        }

        private static int[] Places(int[][] starts) => starts.Select(start => IndexOf(start[0], start[1])).ToArray();

        /// <summary>Surah and verse where each juz and each page of the mushaf starts.</summary>
        [DataContract]
        private sealed class Parts
        {
            [DataMember(Name = "juzs")] public int[][] Juzs { get; private set; }
            [DataMember(Name = "pages")] public int[][] Pages { get; private set; }
        }
    }
}
