using System.Globalization;
using System.Windows.Data;

namespace ShoeStoreApp.Converters
{
    public class DiscountGreaterThan15Converter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is byte discount)
            {
                return discount >= 15;
            }
            return false;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
