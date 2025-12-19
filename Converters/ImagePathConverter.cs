using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace ShoeStoreApp.Converters
{
    public class ImagePathConverter : IValueConverter
    {
        public object? Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            try
            {
                var imagePath = value as string;
                var baseDirectory = AppDomain.CurrentDomain.BaseDirectory;

                // Try to find the image
                string fullPath;

                if (string.IsNullOrEmpty(imagePath))
                {
                    // Use default image
                    fullPath = Path.Combine(baseDirectory, "Данные", "Модуль 1", "import", "picture.png");
                    System.Diagnostics.Debug.WriteLine($"ImagePathConverter: Using default image - {fullPath}");
                }
                else
                {
                    // Try with provided path
                    fullPath = Path.Combine(baseDirectory, "Данные", "Модуль 1", "import", imagePath);
                    System.Diagnostics.Debug.WriteLine($"ImagePathConverter: Trying path - {fullPath}, Exists: {File.Exists(fullPath)}");
                }

                if (File.Exists(fullPath))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.UriSource = new Uri(fullPath, UriKind.Absolute);
                    bitmap.EndInit();
                    bitmap.Freeze();
                    System.Diagnostics.Debug.WriteLine($"ImagePathConverter: Successfully loaded image - {fullPath}");
                    return bitmap;
                }
                else
                {
                    System.Diagnostics.Debug.WriteLine($"ImagePathConverter: File not found - {fullPath}");
                    // Try default image as fallback
                    var defaultPath = Path.Combine(baseDirectory, "Данные", "Модуль 1", "import", "picture.png");
                    if (File.Exists(defaultPath))
                    {
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.UriSource = new Uri(defaultPath, UriKind.Absolute);
                        bitmap.EndInit();
                        bitmap.Freeze();
                        System.Diagnostics.Debug.WriteLine($"ImagePathConverter: Using fallback default image - {defaultPath}");
                        return bitmap;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ImagePathConverter error: {ex.Message}");
            }

            return null;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
