using System.ComponentModel;

namespace SalahTimes.Core
{
    /// <summary>
    /// The app is in Albanian or in English. The prayers keep their Albanian names in both, and the names of the
    /// surahs and reciters are the English ones, because that is how they are known here.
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
            set
            {
                english = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(English)));
            }
        }

        public static string Say(string albanian, string english) => Current.english ? english : albanian;
    }
}
