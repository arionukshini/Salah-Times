using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Markup;
using SalahTimes.Core;

namespace SalahTimes.Controls
{
    /// <summary>A text in both languages, which follows the settings: {c:Say 'Mbyll', 'Close'}.</summary>
    public sealed class Say : MarkupExtension, IValueConverter
    {
        private readonly string albanian;
        private readonly string english;

        public Say(string albanian, string english)
        {
            this.albanian = albanian;
            this.english = english;
        }

        public override object ProvideValue(IServiceProvider services) => Make().ProvideValue(services);

        /// <summary>The same for what is made in code.</summary>
        internal static void Bind(DependencyObject target, DependencyProperty property, string albanian, string english) =>
            BindingOperations.SetBinding(target, property, new Say(albanian, english).Make());

        private Binding Make() => new Binding(nameof(Texts.EnglishText)) { Source = Texts.Current, Mode = BindingMode.OneWay, Converter = this };

        public object Convert(object value, Type target, object parameter, CultureInfo culture) => (bool)value ? english : albanian;

        public object ConvertBack(object value, Type target, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
