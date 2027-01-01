using System;
using System.Globalization;

namespace SalahTimes.Core
{
    /// <summary>How numbers and places of the reading are written, the same everywhere.</summary>
    internal static class ReadingWords
    {
        public static string Verses(int count) => count == 1 ? Texts.Say("1 ajet", "1 verse") : count + Texts.Say(" ajete", " verses");

        public static string Days(int count) => count == 1 ? Texts.Say("1 ditë", "1 day") : count + Texts.Say(" ditë", " days");

        /// <summary>"16. An-Nahl"</summary>
        public static string Name(Surah surah) => $"{surah.Number}. {surah.English}";

        /// <summary>"16. An-Nahl 27"</summary>
        public static string Name(Verse verse) => $"{Name(verse.Surah)} {verse.Ayah}";

        /// <summary>1390, 10.9K, 1.2M. Stars when the user does not want to see it.</summary>
        public static string Hasanat(long number)
        {
            if (ReaderSettings.Current.HideHasanat) return "∗∗∗";
            return number < 10000 ? number.ToString()
                : number < 1000000 ? (Math.Floor(number / 100.0) / 10).ToString("0.#", CultureInfo.InvariantCulture) + "K"
                : (Math.Floor(number / 100000.0) / 10).ToString("0.#", CultureInfo.InvariantCulture) + "M";
        }

        /// <summary>What a click on that number does.</summary>
        public static string HideHasanat => ReaderSettings.Current.HideHasanat ? Texts.Say("Shfaq hasanatet", "Show the hasanat") : Texts.Say("Fshih hasanatet", "Hide the hasanat");

        public static string Time(int seconds) => seconds < 60 ? seconds + " s"
            : seconds < 3600 ? seconds / 60 + " min"
            : $"{seconds / 3600} {Texts.Say("orë", "h")} {seconds / 60 % 60} min";
    }
}
