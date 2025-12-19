using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;
using ShoeStoreApp.Data;
using ShoeStoreApp.Models;
using System.Drawing;
using System.Drawing.Imaging;

namespace ShoeStoreApp
{
    public partial class ProductEditWindow : Window
    {
        private ShoeStoreDbContext _context;
        private Product? _product;
        private readonly bool _isEditMode;
        private string? _newImagePath;
        private readonly string _imagesFolder;

        public Product? EditedProduct { get; private set; }

        public ProductEditWindow(ShoeStoreDbContext context, Product? product = null)
        {
            InitializeComponent();
            _context = context;
            _product = product;
            _isEditMode = product != null;

            _imagesFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Данные", "Модуль 1", "import");
            Directory.CreateDirectory(_imagesFolder);

            LoadComboBoxData();

            if (_isEditMode && _product != null)
            {
                TitleTextBlock.Text = "Редактирование товара";
                LoadProductData();
            }
            else
            {
                TitleTextBlock.Text = "Добавление товара";
                ArticleNumberTextBox.Text = "(автоматически)";
            }

            Loaded += ProductEditWindow_Loaded;
        }

        private async void ProductEditWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadComboBoxData();
        }

        private async Task LoadComboBoxData()
        {
            using var context = new ShoeStoreDbContext(); // Новый контекст

            var data = await context.Products
                .Select(p => new { p.Category, p.Manufacturer })
                .ToListAsync(); // Один запрос

            var categories = data
                .Where(x => !string.IsNullOrEmpty(x.Category))
                .Select(x => x.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToList();

            var manufacturers = data
                .Where(x => !string.IsNullOrEmpty(x.Manufacturer))
                .Select(x => x.Manufacturer)
                .Distinct()
                .OrderBy(m => m)
                .ToList();

            // UI поток
            await Dispatcher.InvokeAsync(() =>
            {
                CategoryComboBox.ItemsSource = categories;
                ManufacturerComboBox.ItemsSource = manufacturers;
            });
        }

        private void LoadProductData()
        {
            if (_product == null) return;

            ArticleNumberTextBox.Text = _product.ArticleNumber;
            NameTextBox.Text = _product.Name;
            DescriptionTextBox.Text = _product.Description;
            CategoryComboBox.Text = _product.Category;
            ManufacturerComboBox.Text = _product.Manufacturer;
            SupplierTextBox.Text = _product.Supplier;
            CostTextBox.Text = _product.Cost.ToString("N2");
            DiscountTextBox.Text = _product.DiscountAmount?.ToString() ?? "";
            QuantityTextBox.Text = _product.QuantityInStock.ToString();

            if (!string.IsNullOrEmpty(_product.Photo))
            {
                var imagePath = Path.Combine(_imagesFolder, _product.Photo);
                if (File.Exists(imagePath))
                {
                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.UriSource = new Uri(imagePath, UriKind.Absolute);
                    bitmap.EndInit();
                    ProductImage.Source = bitmap;
                }
            }
        }

        private void SelectImageButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Filter = "Image files (*.png;*.jpg;*.jpeg)|*.png;*.jpg;*.jpeg",
                Title = "Выберите изображение товара"
            };

            if (dialog.ShowDialog() == true)
            {
                try
                {
                    using var original = System.Drawing.Image.FromFile(dialog.FileName);

                    if (original.Width > 300 || original.Height > 200)
                    {
                        var result = MessageBox.Show(
                            $"Изображение будет изменено до размера 300x200 пикселей.\nТекущий размер: {original.Width}x{original.Height}\n\nПродолжить?",
                            "Изменение размера",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Question);

                        if (result != MessageBoxResult.Yes) return;

                        using var resized = ResizeImage(original, 300, 200);
                        var tempPath = Path.Combine(Path.GetTempPath(), $"temp_{Guid.NewGuid()}.png");
                        resized.Save(tempPath, ImageFormat.Png);
                        _newImagePath = tempPath;
                    }
                    else
                    {
                        _newImagePath = dialog.FileName;
                    }

                    var bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.UriSource = new Uri(_newImagePath, UriKind.Absolute);
                    bitmap.EndInit();
                    ProductImage.Source = bitmap;
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка загрузки изображения: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private System.Drawing.Image ResizeImage(System.Drawing.Image image, int maxWidth, int maxHeight)
        {
            var ratioX = (double)maxWidth / image.Width;
            var ratioY = (double)maxHeight / image.Height;
            var ratio = Math.Min(ratioX, ratioY);

            var newWidth = (int)(image.Width * ratio);
            var newHeight = (int)(image.Height * ratio);

            var newImage = new Bitmap(newWidth, newHeight);
            using var graphics = Graphics.FromImage(newImage);
            graphics.CompositingQuality = System.Drawing.Drawing2D.CompositingQuality.HighQuality;
            graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.HighQuality;
            graphics.DrawImage(image, 0, 0, newWidth, newHeight);

            return newImage;
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            ErrorTextBlock.Visibility = Visibility.Collapsed;

            if (!ValidateInput())
                return;

            try
            {
                var name = NameTextBox.Text.Trim();
                var description = DescriptionTextBox.Text.Trim();
                var category = CategoryComboBox.Text.Trim();
                var manufacturer = ManufacturerComboBox.Text.Trim();
                var supplier = SupplierTextBox.Text.Trim();
                var cost = decimal.Parse(CostTextBox.Text.Trim());
                var discount = string.IsNullOrWhiteSpace(DiscountTextBox.Text) ? (byte?)null : byte.Parse(DiscountTextBox.Text.Trim());
                var quantity = int.Parse(QuantityTextBox.Text.Trim());

                string? photoFileName = null;
                if (_newImagePath != null)
                {
                    photoFileName = $"{Guid.NewGuid()}.png";
                    var destPath = Path.Combine(_imagesFolder, photoFileName);
                    File.Copy(_newImagePath, destPath, true);

                    if (_isEditMode && !string.IsNullOrEmpty(_product?.Photo))
                    {
                        var oldPath = Path.Combine(_imagesFolder, _product.Photo);
                        if (File.Exists(oldPath))
                        {
                            try { File.Delete(oldPath); } catch { }
                        }
                    }
                }

                if (_isEditMode && _product != null)
                {
                    _product.Name = name;
                    _product.Description = description;
                    _product.Category = category;
                    _product.Manufacturer = manufacturer;
                    _product.Supplier = supplier;
                    _product.Cost = cost;
                    _product.DiscountAmount = discount;
                    _product.QuantityInStock = quantity;
                    if (photoFileName != null)
                        _product.Photo = photoFileName;

                    EditedProduct = _product;
                }
                else
                {
                    var articleNumber = await GenerateArticleNumber();

                    _product = new Product
                    {
                        ArticleNumber = articleNumber,
                        Name = name,
                        Description = description,
                        Category = category,
                        Manufacturer = manufacturer,
                        Supplier = supplier,
                        Cost = cost,
                        DiscountAmount = discount,
                        QuantityInStock = quantity,
                        Photo = photoFileName ?? "picture.png"
                    };

                    _context.Products.Add(_product);
                    EditedProduct = _product;
                }

                await _context.SaveChangesAsync();

                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                ShowError($"Ошибка сохранения: {ex.Message}");
            }
        }

        private async Task<string> GenerateArticleNumber()
        {
            var lastProduct = await _context.Products
                .OrderByDescending(p => p.ArticleNumber)
                .FirstOrDefaultAsync();

            if (lastProduct == null)
                return "A000001";

            var lastNumber = lastProduct.ArticleNumber;
            if (lastNumber.Length > 1 && int.TryParse(lastNumber.Substring(1), out var num))
            {
                return $"A{(num + 1):D6}";
            }

            return $"A{DateTime.Now.Ticks % 1000000:D6}";
        }

        private bool ValidateInput()
        {
            if (string.IsNullOrWhiteSpace(NameTextBox.Text))
            {
                ShowError("Введите наименование товара");
                return false;
            }

            if (string.IsNullOrWhiteSpace(CategoryComboBox.Text))
            {
                ShowError("Выберите категорию товара");
                return false;
            }

            if (string.IsNullOrWhiteSpace(ManufacturerComboBox.Text))
            {
                ShowError("Выберите производителя");
                return false;
            }

            if (string.IsNullOrWhiteSpace(SupplierTextBox.Text))
            {
                ShowError("Введите поставщика");
                return false;
            }

            if (!decimal.TryParse(CostTextBox.Text.Trim(), out var cost) || cost < 0)
            {
                ShowError("Введите корректную цену (неотрицательное число)");
                return false;
            }

            if (!string.IsNullOrWhiteSpace(DiscountTextBox.Text))
            {
                if (!byte.TryParse(DiscountTextBox.Text.Trim(), out var discount) || discount > 100)
                {
                    ShowError("Введите корректную скидку (0-100)");
                    return false;
                }
            }

            if (!int.TryParse(QuantityTextBox.Text.Trim(), out var quantity) || quantity < 0)
            {
                ShowError("Введите корректное количество (неотрицательное число)");
                return false;
            }

            return true;
        }

        private void ShowError(string message)
        {
            ErrorTextBlock.Text = message;
            ErrorTextBlock.Visibility = Visibility.Visible;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}