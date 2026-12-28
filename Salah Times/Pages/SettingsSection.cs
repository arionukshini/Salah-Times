using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using SalahTimes.Controls;

namespace SalahTimes.Pages
{
    /// <summary>One part of the settings: cards with rows in them. Its texts follow the language.</summary>
    internal abstract class SettingsSection : StackPanel
    {
        private StackPanel card;

        protected App App { get; } = (App)Application.Current;

        /// <summary>A new card. What comes next goes into it.</summary>
        protected void StartCard()
        {
            card = new StackPanel();
            Children.Add(new Border { Style = Find("Group"), Padding = new Thickness(24, 10, 24, 10), Margin = new Thickness(0, 0, 0, 14), Child = card });
        }

        /// <summary>A small title over the next card.</summary>
        protected void AddHeading(string albanian, string english, string noteAlbanian = null, string noteEnglish = null)
        {
            var title = new TextBlock { FontSize = 18, FontWeight = FontWeights.SemiBold, Margin = new Thickness(4, Children.Count == 0 ? 0 : 10, 0, noteAlbanian == null ? 10 : 0) };
            Say.Bind(title, TextBlock.TextProperty, albanian, english);
            Children.Add(title);
            if (noteAlbanian == null) return;
            var note = new TextBlock { Style = Find("Note"), Margin = new Thickness(4, 0, 0, 10) };
            Say.Bind(note, TextBlock.TextProperty, noteAlbanian, noteEnglish);
            Children.Add(note);
        }

        /// <summary>A title and a note on the left, and what changes it on the right.</summary>
        protected DockPanel AddRow(string albanian, string english, string noteAlbanian, string noteEnglish, FrameworkElement control = null)
        {
            var row = new DockPanel { Style = Find("Row") };
            if (control != null)
            {
                DockPanel.SetDock(control, Dock.Right);
                if (!(control is Switch)) control.Margin = new Thickness(20, 0, 0, 0);
                control.VerticalAlignment = VerticalAlignment.Center;
                row.Children.Add(control);
            }
            var texts = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            var title = new TextBlock { Style = Find("RowTitle") };
            Say.Bind(title, TextBlock.TextProperty, albanian, english);
            texts.Children.Add(title);
            if (noteAlbanian != null)
            {
                var note = new TextBlock { Style = Find("Note") };
                Say.Bind(note, TextBlock.TextProperty, noteAlbanian, noteEnglish);
                texts.Children.Add(note);
            }
            row.Children.Add(texts);
            card.Children.Add(row);
            return row;
        }

        protected Switch AddSwitch(string albanian, string english, string noteAlbanian, string noteEnglish, bool value, Action<bool> change)
        {
            var control = new Switch { IsChecked = value };
            Say.Bind(control, AutomationProperties.NameProperty, albanian, english);
            control.Checked += (sender, args) => change(true);
            control.Unchecked += (sender, args) => change(false);
            AddRow(albanian, english, noteAlbanian, noteEnglish, control);
            return control;
        }

        protected void Add(UIElement element) => card.Children.Add(element);

        protected static TextBlock MakeNote(string albanian, string english)
        {
            var note = new TextBlock { Style = Find("Note"), Margin = new Thickness(0, 8, 0, 8) };
            Say.Bind(note, TextBlock.TextProperty, albanian, english);
            return note;
        }

        protected static ToggleButton MakeChoice(object content, object end, bool chosen) =>
            new ToggleButton { Style = Find("ChoiceRow"), Content = content, Tag = end, IsChecked = chosen };

        /// <summary>A row of a list where exactly one is chosen.</summary>
        protected void AddOneOf(ToggleButton row, Func<bool> chosen, Action choose)
        {
            row.Checked += (sender, args) =>
            {
                if (!chosen()) choose(); // before the others look whether it is still them
                foreach (ToggleButton other in Children.OfType<ToggleButton>().Where(other => other != row)) other.IsChecked = false;
            };
            row.Unchecked += (sender, args) => row.IsChecked = chosen();
            Children.Add(row);
        }

        protected static Style Find(string name) => (Style)Application.Current.FindResource(name);

        protected static Geometry FindIcon(string name) => (Geometry)Application.Current.FindResource(name);
    }
}
