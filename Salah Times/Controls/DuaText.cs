using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using SalahTimes.Core;

namespace SalahTimes.Controls
{
    /// <summary>The words of a dua: Arabic, how to say it, a line, and what it means.</summary>
    internal sealed class DuaText : StackPanel
    {
        private readonly TextBlock arabic = new TextBlock { FlowDirection = FlowDirection.RightToLeft, TextWrapping = TextWrapping.Wrap, LineStackingStrategy = LineStackingStrategy.BlockLineHeight };
        private readonly TextBlock spoken = new TextBlock { Foreground = Palette.Sky.Brush(), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 14, 0, 0) };
        private readonly TextBlock meaning = new TextBlock { TextWrapping = TextWrapping.Wrap };
        private readonly double size; // of the Arabic, compared to the one in the settings
        private readonly double fontSize; // of the other two, when the settings have the usual one

        public DuaText(double size, double fontSize, bool centered)
        {
            this.size = size;
            this.fontSize = fontSize;
            arabic.SetResourceReference(TextBlock.FontFamilyProperty, "Mushaf");
            arabic.Foreground = Palette.Ink.Brush();
            meaning.Foreground = Palette.Ink.Brush();
            if (centered) arabic.TextAlignment = spoken.TextAlignment = meaning.TextAlignment = TextAlignment.Center;
            Children.Add(arabic);
            Children.Add(spoken);
            Children.Add(new Border { Height = 1, Background = Palette.Line.Brush(), Margin = new Thickness(0, 14, 0, 14) });
            Children.Add(meaning);
            Loaded += (sender, args) =>
            {
                ReaderSettings.Current.Changed += Follow;
                Follow();
            };
            Unloaded += (sender, args) => ReaderSettings.Current.Changed -= Follow;
        }

        public void Show(Dua dua)
        {
            arabic.Text = dua.Arabic;
            spoken.Text = dua.Transliteration;
            meaning.Text = dua.Meaning;
            Follow();
        }

        private void Resize(TextBlock text, double chosen)
        {
            text.FontSize = Math.Round(fontSize * chosen / ReaderSettings.UsualText);
            text.LineHeight = Math.Round(text.FontSize * 1.5);
        }

        private void Follow()
        {
            ReaderSettings settings = ReaderSettings.Current;
            // The long ones are a little smaller, so more of them fits on one page.
            double length = arabic.Text.Length > 300 ? 0.85 : 1;
            arabic.FontSize = Math.Max(18, Math.Round(settings.ArabicSize * size * length));
            // The font asks for more room between the lines than it needs.
            arabic.LineHeight = Math.Round(arabic.FontSize * 2.3);
            Resize(spoken, settings.TransliterationSize);
            Resize(meaning, settings.TranslationSize);
            spoken.Visibility = settings.Transliteration ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
