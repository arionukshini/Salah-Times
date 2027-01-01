using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Media;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    /// <summary>The goal, what happens after a verse, and the colors.</summary>
    internal sealed class ReadingSection : SettingsSection
    {
        private static readonly int[] Goals = { 1, 3, 5, 10, 15, 20, 30, 50, 75, 100, 150, 200 };

        private readonly ReaderSettings settings = ReaderSettings.Current;

        public ReadingSection()
        {
            StartCard();
            var goal = new Stepper { TextWidth = 50, Text = settings.Goal.ToString() };
            goal.Describe(Texts.Say("Qëllimi i ditës", "Daily goal"));
            goal.Stepped += step =>
            {
                settings.Goal = step > 0 ? Goals.FirstOrDefault(item => item > settings.Goal) : Goals.LastOrDefault(item => item < settings.Goal);
                if (settings.Goal == 0) settings.Goal = step > 0 ? Goals[Goals.Length - 1] : Goals[0];
                goal.Text = settings.Goal.ToString();
                ReadingLog.Current.CheckGoal(settings.Goal);
                settings.Apply();
            };
            AddRow("Qëllimi i ditës", "Daily goal", "Sa ajete do të lexosh çdo ditë.", "How many verses you want to read every day.", goal);
            AddSwitch("Fshih hasanatet", "Hide hasanat", "Në vend të numrit shfaqet ∗∗∗, por vazhdon të numërohet. Mund të klikosh edhe vetë numrin.", "You see ∗∗∗ in place of the number, but it is still counted. You can also click the number itself.",
                settings.HideHasanat, value => settings.HideHasanat = Changed(value));

            AddHeading("Zëri i ajeteve", "Audio of the verses");
            StartCard();
            AddSwitch("Luaj vetë", "Autoplay", "Pasi e nis zërin, edhe ajeti tjetër luhet kur shtyp Tjetri. Pa e nisur, lexon në qetësi.", "Once you started the audio, the next verse also plays when you press Next. Until then it stays quiet.",
                settings.PlayOnNext, value => settings.PlayOnNext = Changed(value));
            AddSwitch("Vazhdo vetë", "Auto next", "Kur mbaron zëri, vjen vetë ajeti tjetër. Pa këtë, pret derisa të shtypësh Tjetri.", "When the audio ends, the next verse comes by itself. Without this, it waits until you press Next.",
                settings.AutoNext, value => settings.AutoNext = Changed(value));

            AddHeading("Ngjyrat e leximit", "Reading colors");
            StartCard();
            var themes = new WrapPanel { Margin = new Thickness(-6, 8, -6, 2) };
            for (int i = 0; i < ReaderTheme.All.Length; i++) themes.Children.Add(MakeTheme(i));
            Add(themes);

            // The value goes into its place first, and then everybody is told.
            bool Changed(bool value)
            {
                Dispatcher.BeginInvoke(new Action(settings.Apply));
                return value;
            }
        }

        /// <summary>A little reader in the colors of the theme.</summary>
        private UIElement MakeTheme(int index)
        {
            ReaderTheme theme = ReaderTheme.All[index];
            var page = new RoundClip { Radius = 14, Width = 96, Height = 76 };
            page.Children.Add(new Border { Background = Palette.Night.Brush() });
            page.Children.Add(new Border { Background = theme.Glow(false) });
            page.Children.Add(new Border { Background = theme.Glow(true) });
            page.Children.Add(new Border { Height = 5, CornerRadius = new CornerRadius(2.5), Background = theme.Color.Brush(), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(11, 12, 32, 0) });
            page.Children.Add(new Border { Height = 26, CornerRadius = new CornerRadius(8), Background = Color.FromRgb(1, 4, 8).Brush(), Margin = new Thickness(11, 2, 11, 0) });
            page.Children.Add(new Border { Height = 10, Width = 24, CornerRadius = new CornerRadius(5), Background = theme.Color.Brush(), HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 11, 9) });

            var stack = new StackPanel();
            var edge = new Border { CornerRadius = new CornerRadius(18), BorderThickness = new Thickness(2), Padding = new Thickness(2), Child = page };
            stack.Children.Add(edge);
            stack.Children.Add(new TextBlock { Text = theme.Name, FontSize = 14, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0) });
            var choice = new RadioButton { Style = Find("BareRadio"), GroupName = "readerTheme", Content = stack, Margin = new Thickness(6), Foreground = Palette.Ink.Brush() };
            AutomationProperties.SetName(choice, theme.Name);
            choice.Checked += (sender, args) =>
            {
                edge.BorderBrush = Palette.Sky.Brush();
                if (settings.Theme == index) return;
                settings.Theme = index;
                settings.Apply();
            };
            choice.Unchecked += (sender, args) => edge.BorderBrush = Brushes.Transparent;
            edge.BorderBrush = Brushes.Transparent;
            choice.IsChecked = settings.Theme == index;
            return choice;
        }
    }

    /// <summary>Whose voice reads the verses, and how fast.</summary>
    internal sealed class ReciterSection : SettingsSection
    {
        private readonly ReaderSettings settings = ReaderSettings.Current;
        private readonly VersePlayer voice = new VersePlayer(((App)Application.Current).Player);
        private readonly Dictionary<VerseReciter, Icon> speakers = new Dictionary<VerseReciter, Icon>();
        private VerseReciter heard; // the sample that plays

        public ReciterSection()
        {
            StartCard();
            var number = new TextBlock { Width = 52, FontWeight = FontWeights.SemiBold, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            Typography.SetNumeralAlignment(number, FontNumeralAlignment.Tabular);
            var slider = new Scrubber { Knob = true, Live = true, Minimum = 0.5, Maximum = 2, SmallChange = 0.25, Height = 36, Value = settings.Speed, FocusVisualStyle = Find("FocusRing") };
            AutomationProperties.SetName(slider, Texts.Say("Shpejtësia e zërit", "Speed of the voice"));
            slider.Moved += value =>
            {
                double speed = Math.Round(value * 4) / 4;
                slider.Value = speed;
                number.Text = Write(speed);
                if (settings.Speed == speed) return;
                settings.Speed = speed;
                voice.FollowSpeed();
                settings.Apply();
            };
            number.Text = Write(settings.Speed);
            AddRow("Shpejtësia e zërit", "Speed of the voice", null, null);
            var line = new DockPanel { Margin = new Thickness(0, -6, 0, 10) };
            DockPanel.SetDock(number, Dock.Right);
            line.Children.Add(number);
            line.Children.Add(slider);
            Add(line);

            AddHeading("Zgjidh recituesin", "Choose a reciter", "Me altoparlantin dëgjon si tingëllon.", "The speaker lets you hear how he sounds.");
            foreach (VerseReciter reciter in VerseReciter.All) AddReciter(reciter);
            voice.Changed += ShowSpeakers;
            Unloaded += (sender, args) => voice.Stop();
        }

        private void AddReciter(VerseReciter reciter)
        {
            var speaker = new Icon { Data = FindIcon("IconVolume"), Size = 19 };
            speakers.Add(reciter, speaker);
            var listen = new Button { Style = Find("PlayerButton"), Width = 40, Height = 40, Content = speaker };
            AutomationProperties.SetName(listen, Texts.Say("Dëgjo: ", "Listen: ") + reciter.Name);
            listen.Click += (sender, args) =>
            {
                args.Handled = true; // it does not choose him
                bool stop = heard == reciter && voice.Playing;
                heard = reciter;
                if (stop) voice.Stop();
                else voice.Play(QuranText.Find(1, 1), reciter);
            };

            ToggleButton row = MakeChoice(reciter.Name, listen, reciter == VerseReciter.Chosen);
            AutomationProperties.SetName(row, reciter.Name);
            AddOneOf(row, () => settings.Reciter == reciter.Number, () =>
            {
                settings.Reciter = reciter.Number;
                settings.Apply();
            });
        }

        private void ShowSpeakers()
        {
            foreach (var speaker in speakers) speaker.Value.Data = FindIcon(voice.Playing && speaker.Key == heard ? "IconPause" : "IconVolume");
        }

        private static string Write(double speed) => speed.ToString("0.##", CultureInfo.InvariantCulture) + "×";
    }

    /// <summary>What stands under a verse: how it is read, and up to two translations in their order.</summary>
    internal sealed class TranslationSection : SettingsSection
    {
        private readonly ReaderSettings settings = ReaderSettings.Current;

        public TranslationSection()
        {
            StartCard();
            AddSwitch("Shfaq transliterimin", "Show the transliteration", "Si lexohet arabishtja, me shkronja latine. Edhe te duatë.", "How the Arabic is read, in Latin letters. In the duas too.", settings.Transliteration, value =>
            {
                settings.Transliteration = value;
                settings.Apply();
            });
            AddSwitch("Shfaq përkthimin", "Show the translation", null, null, settings.Translation, value =>
            {
                settings.Translation = value;
                settings.Apply();
            });

            AddHeading("Zgjidh deri në dy përkthime", "Choose up to two translations", "I pari del sipër. Kliko përsëri për ta hequr.", "The first one is on top. Click again to take it out.");
            foreach (Translation translation in Translation.All) Children.Add(MakeRow(translation));
            ShowOrder();
        }

        private UIElement MakeRow(Translation translation)
        {
            var texts = new TextBlock { TextTrimming = TextTrimming.CharacterEllipsis };
            texts.Inlines.Add(new Run(translation.Name));
            texts.Inlines.Add(new Run("   " + translation.Language) { Foreground = Palette.Faint.Brush(), FontWeight = FontWeights.Normal });
            var number = new TextBlock { FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = Palette.Night.Brush(), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var badge = new Border { Width = 28, Height = 28, CornerRadius = new CornerRadius(14), Background = Brushes.White, Margin = new Thickness(0, 0, 6, 0), Child = number };
            ToggleButton row = MakeChoice(texts, badge, settings.Translations.Contains(translation.Id));
            row.DataContext = translation;
            AutomationProperties.SetName(row, $"{translation.Name}, {translation.Language}");
            row.Checked += (sender, args) => Choose(translation, true);
            row.Unchecked += (sender, args) => Choose(translation, false);
            return row;
        }

        private void Choose(Translation translation, bool value)
        {
            if (settings.Translations.Contains(translation.Id) == value) return;
            settings.Translations.Remove(translation.Id);
            if (value) settings.Translations.Add(translation.Id);
            ShowOrder();
            settings.Apply();
        }

        private void ShowOrder()
        {
            foreach (ToggleButton row in Children.OfType<ToggleButton>())
            {
                int place = settings.Translations.IndexOf(((Translation)row.DataContext).Id);
                var badge = (Border)row.Tag;
                badge.Visibility = place < 0 ? Visibility.Hidden : Visibility.Visible;
                ((TextBlock)badge.Child).Text = (place + 1).ToString();
                row.IsEnabled = place >= 0 || settings.Translations.Count < ReaderSettings.MostTranslations;
            }
        }
    }

    /// <summary>How big each text is, with an example that grows with it.</summary>
    internal sealed class TextSection : SettingsSection
    {
        private readonly ReaderSettings settings = ReaderSettings.Current;

        public TextSection()
        {
            var arabic = new TextBlock { Text = QuranText.At(0).Arabic, FlowDirection = FlowDirection.RightToLeft, Foreground = Brushes.White };
            arabic.SetResourceReference(TextBlock.FontFamilyProperty, "Mushaf");
            AddHeading("Arabishtja", "Arabic");
            AddSize(arabic, 24, 72, 4, settings.ArabicSize, value => settings.ArabicSize = value);

            var spoken = new TextBlock { Text = "bismi l-lahi l-raḥmāni l-raḥīmi", Foreground = Palette.Sky.Brush() };
            AddHeading("Transliterimi", "Transliteration");
            AddSize(spoken, 12, 36, 2, settings.TransliterationSize, value => settings.TransliterationSize = value);
            AddBold(spoken, settings.TransliterationBold, value => settings.TransliterationBold = value);

            var meaning = new TextBlock();
            Say.Bind(meaning, TextBlock.TextProperty, "Me emrin e Allahut, të Gjithëmëshirshmit, Mëshirëplotit.", "In the name of Allah, the Most Gracious, the Most Merciful.");
            AddHeading("Përkthimi", "Translation");
            AddSize(meaning, 12, 36, 2, settings.TranslationSize, value => settings.TranslationSize = value);
            AddBold(meaning, settings.TranslationBold, value => settings.TranslationBold = value);
        }

        private void AddSize(TextBlock example, double smallest, double largest, double step, double size, Action<double> change)
        {
            StartCard();
            example.FontSize = size;
            example.TextAlignment = TextAlignment.Center;
            example.TextWrapping = TextWrapping.Wrap;
            example.VerticalAlignment = VerticalAlignment.Center;
            Add(new Grid { MinHeight = 84, Margin = new Thickness(0, 8, 0, 0), Children = { example } });

            var slider = new Scrubber { Knob = true, Live = true, Minimum = smallest, Maximum = largest, SmallChange = step, Height = 36, Value = size, FocusVisualStyle = Find("FocusRing") };
            AutomationProperties.SetName(slider, Texts.Say("Madhësia e tekstit", "Text size"));
            slider.Moved += value =>
            {
                double chosen = Math.Round(value / step) * step;
                slider.Value = chosen;
                if (example.FontSize == chosen) return;
                example.FontSize = chosen;
                change(chosen);
                settings.Apply();
            };
            var line = new DockPanel { Margin = new Thickness(0, 6, 0, 10) };
            var small = new Icon { Data = FindIcon("IconTextSize"), Size = 17, Foreground = Palette.Muted.Brush(), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
            var big = new Icon { Data = FindIcon("IconTextSize"), Size = 26, Foreground = Palette.Muted.Brush(), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 0, 0) };
            DockPanel.SetDock(big, Dock.Right);
            line.Children.Add(small);
            line.Children.Add(big);
            line.Children.Add(slider);
            Add(line);
        }

        private void AddBold(TextBlock example, bool bold, Action<bool> change)
        {
            void Show(bool value) => example.FontWeight = value ? FontWeights.SemiBold : FontWeights.Normal;
            Show(bold);
            AddSwitch("Shkronja të trasha", "Bold", null, null, bold, value =>
            {
                Show(value);
                change(value);
                settings.Apply();
            });
        }
    }
}
