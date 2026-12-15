using System;
using System.Globalization;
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

        public override object ProvideValue(IServiceProvider services) =>
            new Binding(nameof(Texts.EnglishText)) { Source = Texts.Current, Mode = BindingMode.OneWay, Converter = this }.ProvideValue(services);

        public object Convert(object value, Type target, object parameter, CultureInfo culture) => (bool)value ? english : albanian;

        public object ConvertBack(object value, Type target, object parameter, CultureInfo culture) => throw new NotSupportedException();
    }
}
