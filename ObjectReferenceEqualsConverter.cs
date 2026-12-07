using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace Store.Views.Converters
{
    /// <summary>
    /// Сравнивает два объекта по ссылке (values[0] и values[1]).
    /// При ConverterParameter="visibility" возвращает Visibility.Visible / Collapsed.
    /// При ConverterParameter="techreserv" проверяет также, что values[0] является TechReservAllViewModel.
    /// </summary>
    public class ObjectReferenceEqualsConverter : IMultiValueConverter, IValueConverter
    {
        public static ObjectReferenceEqualsConverter Instance { get; } = new ObjectReferenceEqualsConverter();

        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            var isEqual = values != null
                          && values.Length >= 2
                          && values[0] != null
                          && ReferenceEquals(values[0], values[1]);

            if (string.Equals(parameter as string, "visibility", StringComparison.OrdinalIgnoreCase))
                return isEqual ? Visibility.Visible : Visibility.Collapsed;

            return isEqual;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (string.Equals(parameter as string, "techreserv-visibility", StringComparison.OrdinalIgnoreCase))
                return value is Store.ViewModels.Main.TechReservAllViewModel ? Visibility.Visible : Visibility.Collapsed;

            return value is Store.ViewModels.Main.TechReservAllViewModel;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return Binding.DoNothing;
        }
    }
}
