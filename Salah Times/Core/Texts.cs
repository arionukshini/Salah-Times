using System.ComponentModel;

namespace SalahTimes.Core
{
    /// <summary>
    /// The app is in Albanian or in English. The prayers are called Sabahu and Dreka in both, unless the
    /// user wants Fajr and Dhuhr in the English one. The surahs and reciters always have their English names.
    /// </summary>
    internal sealed class Texts : INotifyPropertyChanged
    {
        private bool english;

        private Texts() { }

        public event PropertyChangedEventHandler PropertyChanged;

        public static Texts Current { get; } = new Texts();

        public bool English
        {
            get => english;
            private set
            {
                english = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(English)));
            }
        }

        /// <summary>"Fajr" and not "Sabahu". It only counts together with English.</summary>
        public bool EnglishPrayers { get; private set; }

        public void Choose(bool english, bool englishPrayers)
        {
            EnglishPrayers = english && englishPrayers;
            English = english;
        }

        public static string Say(string albanian, string english) => Current.english ? english : albanian;
    }
}
