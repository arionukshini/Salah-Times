using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SalahTimes.Controls;
using SalahTimes.Core;

namespace SalahTimes.Pages
{
    /// <summary>
    /// The settings as a list, with the chosen part next to it, or instead of it in a narrow window. The settings page
    /// shows all of them, and the reader only the ones for reading.
    /// </summary>
    public partial class SettingsBoard : UserControl
    {
        private readonly List<Entry> entries = new List<Entry>();
        private string group; // of the one that was added last
        private Entry open;
        private bool narrow;
        private bool inPart; // the part covers the list, when narrow

        public SettingsBoard()
        {
            InitializeComponent();
            Back.Click += (sender, args) => Closed?.Invoke();
            ToList.Click += (sender, args) => GoBack();
            Search.TextChanged += (sender, args) => Filter();
            Search.GotKeyboardFocus += (sender, args) => SearchEdge.BorderBrush = Palette.Accent.Brush();
            Search.LostKeyboardFocus += (sender, args) => SearchEdge.BorderBrush = Palette.Line.Brush();
            SizeChanged += (sender, args) => Arrange(args.NewSize.Width);
            Loaded += (sender, args) =>
            {
                Texts.Current.PropertyChanged += Translate;
                if (open == null) Open(null);
            };
            Unloaded += (sender, args) => Texts.Current.PropertyChanged -= Translate;
        }

        /// <summary>Back to where it was opened from. There is only a button for it when somebody listens.</summary>
        public event Action Closed;

        /// <summary>Only the parts about reading, for the reader.</summary>
        internal void AddReading(string heading)
        {
            Heading.Text = heading;
            Back.Visibility = Visibility.Visible;
            AddReadingParts();
        }

        internal void AddReadingParts()
        {
            Group("Kurani", "Quran");
            Add("reading", "Leximi", "Reading", "IconReading", Color.FromRgb(0x7C, 0x4D, 0xF0), "qëllimi ajete ditë goal verses autoplay luaj vetë vazhdo auto next hasanat fshih hide ngjyra tema theme colors", () => new ReadingSection());
            Add("reciter", "Recituesi", "Reciter", "IconReciter", Color.FromRgb(0xE0, 0x7A, 0x2C), "zëri shpejtësia voice speed audio sudais alafasy dosari", () => new ReciterSection());
            Add("translation", "Përkthimi", "Translation", "IconLanguage", Color.FromRgb(0x1D, 0x82, 0xE8), "transliterimi transliteration anglisht shqip english albanian saheeh ahmeti nahi", () => new TranslationSection());
            Add("text", "Madhësia e tekstit", "Text size", "IconTextSize", Color.FromRgb(0x14, 0x9A, 0x6B), "shkronja font size bold trashë arabisht arabic", () => new TextSection());
            Add("sync", "Sinkronizimi", "Sync", "IconSync", Color.FromRgb(0x0F, 0x87, 0xF1), "telefoni phone laptop pajisja device kodi code iphone", () => new SyncSection());
        }

        internal void Group(string albanian, string english)
        {
            group = english;
            var title = new TextBlock { FontSize = 13, FontWeight = FontWeights.Medium, Foreground = Palette.Faint.Brush(), Margin = new Thickness(6, Rows.Children.Count == 0 ? 0 : 12, 0, 8), Tag = group };
            Say.Bind(title, TextBlock.TextProperty, albanian, english);
            Rows.Children.Add(title);
        }

        /// <param name="words">What else the search finds it by.</param>
        /// <param name="make">Makes the part anew each time it is opened, so it always shows what is set.</param>
        internal void Add(string key, string albanian, string english, string icon, Color color, string words, Func<FrameworkElement> make)
        {
            var entry = new Entry(key, albanian, english, (Geometry)FindResource(icon), color, Quran.Plain($"{albanian} {english} {words}"), make);
            entries.Add(entry);
            entry.Row = new RadioButton { DataContext = entry, GroupName = "settings" + GetHashCode(), Style = (Style)FindResource("SettingsRow"), Tag = group };
            entry.Row.Checked += (sender, args) => Show(entry);
            // In a narrow window the one that was open before can be opened again.
            entry.Row.Click += (sender, args) => Enter();
            Rows.Children.Add(entry.Row);
        }

        /// <summary>Opens a part, or the first one. In a narrow window the list comes first.</summary>
        internal void Open(string key)
        {
            Entry entry = entries.FirstOrDefault(item => item.Key == key) ?? open ?? entries[0];
            inPart = key != null;
            if (open == entry) Show(entry); // it may have changed in the meantime
            else entry.Row.IsChecked = true;
            Arrange(ActualWidth);
        }

        /// <summary>A part was changed from somewhere else.</summary>
        internal void Refresh(string key)
        {
            if (open?.Key == key) Show(open);
        }

        /// <summary>From a part to the list, and from there to where it was opened from. False when that is nowhere.</summary>
        internal bool GoBack()
        {
            if (narrow && inPart)
            {
                inPart = false;
                Arrange(ActualWidth);
                open.Row.Focus();
                List.Enter(-24, 0, ms: Motion.Normal);
                return true;
            }
            if (Closed == null) return false;
            Closed.Invoke();
            return true;
        }

        private void Enter()
        {
            if (!narrow || inPart) return;
            inPart = true;
            Arrange(ActualWidth);
            Focus(); // the row that had it is gone, and Escape has to work
            Part.Enter(24, 0, ms: Motion.Normal);
        }

        private void Show(Entry entry)
        {
            bool other = open != entry;
            open = entry;
            PartTitle.Text = entry.Title;
            PartHost.Content = entry.Make();
            if (!other) return;
            PartScroll.ScrollToTop();
            if (IsLoaded) PartHost.Enter(0, 12, ms: Motion.Normal);
        }

        private void Translate(object sender, PropertyChangedEventArgs args)
        {
            foreach (Entry entry in entries) entry.Rename();
            if (open != null) PartTitle.Text = open.Title;
        }

        private void Filter()
        {
            string wanted = Quran.Plain(Search.Text);
            SearchHint.Visibility = Search.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
            foreach (Entry entry in entries) entry.Row.Visibility = entry.Words.Contains(wanted) ? Visibility.Visible : Visibility.Collapsed;
            foreach (TextBlock title in Rows.Children.OfType<TextBlock>())
            {
                title.Visibility = entries.Any(entry => entry.Row.Tag == title.Tag && entry.Row.Visibility == Visibility.Visible) ? Visibility.Visible : Visibility.Collapsed;
            }
            Nothing.Visibility = entries.All(entry => entry.Row.Visibility != Visibility.Visible) ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Arrange(double width)
        {
            narrow = width < 820;
            ListColumn.Width = narrow ? new GridLength(inPart ? 0 : 1, GridUnitType.Star) : new GridLength(width < 1000 ? 290 : 340);
            PartColumn.Width = new GridLength(narrow && !inPart ? 0 : 1, GridUnitType.Star);
            List.Visibility = narrow && inPart ? Visibility.Collapsed : Visibility.Visible;
            Part.Visibility = narrow && !inPart ? Visibility.Collapsed : Visibility.Visible;
            Part.Margin = new Thickness(narrow ? 0 : 28, 0, 0, 0);
            ToList.Visibility = narrow ? Visibility.Visible : Visibility.Collapsed;
        }

        private sealed class Entry : INotifyPropertyChanged
        {
            private readonly string albanian;
            private readonly string english;

            public Entry(string key, string albanian, string english, Geometry icon, Color color, string words, Func<FrameworkElement> make)
            {
                Key = key;
                this.albanian = albanian;
                this.english = english;
                Icon = icon;
                Color = color.Brush();
                Words = words;
                Make = make;
            }

            public event PropertyChangedEventHandler PropertyChanged;

            public string Key { get; }
            public string Title => Texts.Say(albanian, english);
            public Geometry Icon { get; }
            public Brush Color { get; }
            public string Words { get; }
            public Func<FrameworkElement> Make { get; }
            public RadioButton Row { get; set; }

            public void Rename() => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Title)));
        }
    }
}
