using System;
using System.Linq;
using System.Windows.Controls;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    /// <summary>What is shown in the Quran and how. The same in the settings and in the reader itself.</summary>
    public partial class ReaderOptions : UserControl
    {
        private const double SmallestArabic = 24, LargestArabic = 72, ArabicStep = 4;
        private const double SmallestText = 12, LargestText = 36, TextStep = 2;
        private static readonly int[] Goals = { 1, 3, 5, 10, 15, 20, 30, 50, 75, 100, 150, 200 };

        private readonly ReaderSettings settings = ReaderSettings.Current;
        private bool showing; // it follows a change, and is not the one who makes it

        public ReaderOptions()
        {
            InitializeComponent();
            foreach (Translation item in Translation.English) EnglishBy.Add(item.Name);
            foreach (Translation item in Translation.Albanian) AlbanianBy.Add(item.Name);
            Show(false);

            Bind(Transliteration, value => settings.Transliteration = value);
            Bind(English, value => settings.English = value);
            Bind(Albanian, value => settings.Albanian = value);
            Bind(AutoNext, value => settings.AutoNext = value);
            Bind(PlayOnNext, value => settings.PlayOnNext = value);
            EnglishBy.Selected += index => Change(() => settings.EnglishBy = Translation.English[index].Id);
            AlbanianBy.Selected += index => Change(() => settings.AlbanianBy = Translation.Albanian[index].Id);
            Goal.Stepped += step => Change(() => settings.Goal = NextGoal(step));
            ArabicSize.Stepped += step => Change(() => settings.ArabicSize = Math.Max(SmallestArabic, Math.Min(LargestArabic, settings.ArabicSize + step * ArabicStep)));
            TransliterationSize.Stepped += step => Change(() => settings.TransliterationSize = TextSize(settings.TransliterationSize, step));
            TranslationSize.Stepped += step => Change(() => settings.TranslationSize = TextSize(settings.TranslationSize, step));
            Reciter.Stepped += step => Change(() =>
            {
                int count = VerseReciter.All.Length;
                settings.Reciter = VerseReciter.All[(Array.IndexOf(VerseReciter.All, VerseReciter.Chosen) + step + count) % count].Number;
            });

            Loaded += (sender, args) =>
            {
                settings.Changed += Follow;
                Texts.Current.PropertyChanged += LanguageChanged;
                Show(false);
            };
            Unloaded += (sender, args) =>
            {
                settings.Changed -= Follow;
                Texts.Current.PropertyChanged -= LanguageChanged;
            };
        }

        private void Follow() => Show(true);

        private void LanguageChanged(object sender, EventArgs args) => Show(false);

        private void Show(bool animate)
        {
            showing = true;
            Transliteration.IsChecked = settings.Transliteration;
            English.IsChecked = settings.English;
            Albanian.IsChecked = settings.Albanian;
            AutoNext.IsChecked = settings.AutoNext;
            PlayOnNext.IsChecked = settings.PlayOnNext;
            EnglishRow.Show(settings.English, animate);
            AlbanianRow.Show(settings.Albanian, animate);
            EnglishBy.Select(Array.IndexOf(Translation.English, Translation.Of(Translation.English, settings.EnglishBy)));
            AlbanianBy.Select(Array.IndexOf(Translation.Albanian, Translation.Of(Translation.Albanian, settings.AlbanianBy)));

            Goal.Describe(Texts.Say("Qëllimi i ditës", "Daily goal"));
            Goal.Text = settings.Goal.ToString();
            ArabicSize.Describe(Texts.Say("Madhësia e arabishtes", "Size of the Arabic"));
            ArabicSize.Text = settings.ArabicSize.ToString();
            TransliterationSize.Describe(Texts.Say("Madhësia e transliterimit", "Size of the transliteration"));
            TransliterationSize.Text = settings.TransliterationSize.ToString();
            TranslationSize.Describe(Texts.Say("Madhësia e përkthimit", "Size of the translation"));
            TranslationSize.Text = settings.TranslationSize.ToString();
            Reciter.Describe(Texts.Say("Recituesi", "Reciter"));
            Reciter.Text = VerseReciter.Chosen.Name;
            showing = false;
        }

        private void Bind(Switch control, Action<bool> change)
        {
            control.Checked += (sender, args) => Change(() => change(true));
            control.Unchecked += (sender, args) => Change(() => change(false));
        }

        private void Change(Action change)
        {
            if (showing) return;
            change();
            settings.Apply();
        }

        private static double TextSize(double size, int step) => Math.Max(SmallestText, Math.Min(LargestText, size + step * TextStep));

        /// <summary>Small steps for small goals, and large ones for large goals.</summary>
        private int NextGoal(int step) => step > 0
            ? Goals.FirstOrDefault(goal => goal > settings.Goal) is int more && more > 0 ? more : Goals[Goals.Length - 1]
            : Goals.LastOrDefault(goal => goal < settings.Goal) is int less && less > 0 ? less : Goals[0];
    }
}
