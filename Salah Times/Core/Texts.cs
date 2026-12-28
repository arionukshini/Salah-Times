using System.ComponentModel;

namespace SalahTimes.Core
{
    /// <summary>
    /// The app is in Albanian, and each part of it can be switched to English on its own.
    /// The choices are saved with the other settings.
    /// </summary>
    internal sealed class Texts : INotifyPropertyChanged
    {
        private bool englishText;

        private Texts() { }

        public event PropertyChangedEventHandler PropertyChanged;

        public static Texts Current { get; } = new Texts();

        /// <summary>Surahs and reciters: "Surah Al-Kahf" and not "El-Kehf".</summary>
        public bool EnglishQuran { get; set; } = true;

        /// <summary>"Fajr" and not "Sabahu".</summary>
        public bool EnglishPrayers { get; set; }

        /// <summary>The names of the duas, what they mean and when they are said.</summary>
        public bool EnglishDuas { get; set; }

        /// <summary>Everything that is not a name.</summary>
        public bool EnglishText
        {
            get => englishText;
            set
            {
                englishText = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EnglishText)));
            }
        }

        public static string Say(string albanian, string english) => Current.englishText ? english : albanian;

        public static string SayDua(string albanian, string english) => Current.EnglishDuas ? english : albanian;
    }
}
