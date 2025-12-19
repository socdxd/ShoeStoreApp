using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using ShoeStoreApp.Data;
using ShoeStoreApp.Models;
using ShoeStoreApp.Services;

namespace ShoeStoreApp
{
    public partial class MainWindow : Window
    {
        private readonly ShoeStoreDbContext _context;
        private readonly ExcelImportService _importService;
        private List<Product> _allProducts = new();
        private ObservableCollection<Product> _displayedProducts = new();
        private static ProductEditWindow? _editWindowInstance;
        public string LogoPath => "Icon.png";

        public MainWindow()
        {
            InitializeComponent();
            _context = new ShoeStoreDbContext();
            _importService = new ExcelImportService(_context);

            DataContext = this;

            Loaded += MainWindow_Loaded;
            ProductsListView.SelectionChanged += ProductsListView_SelectionChanged;
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await _context.Database.EnsureCreatedAsync();
                UpdateUIForUserRole();
                await LoadProductsAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка инициализации: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void UpdateUIForUserRole()
        {
            if (CurrentUser.IsGuest)
            {
                Title = "Магазин обуви - Гость";
            }
            else if (CurrentUser.User != null)
            {
                Title = $"Магазин обуви - {CurrentUser.RoleName}: {CurrentUser.User.UserSurname} {CurrentUser.User.UserName}";
            }

            bool canUseFilters = CurrentUser.IsManager || CurrentUser.IsAdmin;
            bool isAdmin = CurrentUser.IsAdmin;

            SearchTextBox.IsEnabled = canUseFilters;
            SortComboBox.IsEnabled = canUseFilters;
            SupplierFilterComboBox.IsEnabled = canUseFilters;
            ResetButton.IsEnabled = canUseFilters;

            ImportButton.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            OrdersButton.Visibility = (CurrentUser.IsManager || isAdmin) ? Visibility.Visible : Visibility.Collapsed;
            AdminPanel.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        }

        private async Task LoadProductsAsync()
        {
            try
            {
                _allProducts = await _context.Products.ToListAsync();
                LoadSupplierFilter();
                ApplyFilters();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки товаров: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void LoadSupplierFilter()
        {
            if (SupplierFilterComboBox == null) return;

            var suppliers = _allProducts
                .Select(p => p.Supplier)
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Distinct()
                .OrderBy(s => s)
                .ToList();

            SupplierFilterComboBox.Items.Clear();
            SupplierFilterComboBox.Items.Add(new ComboBoxItem { Content = "Все поставщики", Tag = "All", IsSelected = true });

            foreach (var supplier in suppliers)
            {
                SupplierFilterComboBox.Items.Add(new ComboBoxItem { Content = supplier, Tag = supplier });
            }
        }

        private void ApplyFilters()
        {
            if (ProductsListView == null || StatusTextBlock == null)
                return;

            var filteredProducts = _allProducts.AsEnumerable();

            var searchText = SearchTextBox?.Text?.ToLower() ?? "";
            if (!string.IsNullOrWhiteSpace(searchText))
            {
                filteredProducts = filteredProducts.Where(p =>
                    p.Name.ToLower().Contains(searchText) ||
                    p.Description.ToLower().Contains(searchText) ||
                    p.Manufacturer.ToLower().Contains(searchText) ||
                    p.Category.ToLower().Contains(searchText) ||
                    p.Supplier.ToLower().Contains(searchText));
            }

            if (SupplierFilterComboBox?.SelectedItem is ComboBoxItem supplierItem)
            {
                var tag = supplierItem.Tag?.ToString();
                if (tag != "All")
                {
                    filteredProducts = filteredProducts.Where(p => p.Supplier == tag);
                }
            }

            if (SortComboBox?.SelectedItem is ComboBoxItem sortItem)
            {
                var tag = sortItem.Tag?.ToString();
                filteredProducts = tag switch
                {
                    "QuantityAsc" => filteredProducts.OrderBy(p => p.QuantityInStock),
                    "QuantityDesc" => filteredProducts.OrderByDescending(p => p.QuantityInStock),
                    _ => filteredProducts
                };
            }

            _displayedProducts.Clear();
            foreach (var product in filteredProducts)
            {
                _displayedProducts.Add(product);
            }

            ProductsListView.ItemsSource = _displayedProducts;
            StatusTextBlock.Text = $"Всего товаров: {_displayedProducts.Count} из {_allProducts.Count}";
        }

        private void ProductsListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            EditProductButton.IsEnabled = ProductsListView.SelectedItem != null && CurrentUser.IsAdmin;
            DeleteProductButton.IsEnabled = ProductsListView.SelectedItem != null && CurrentUser.IsAdmin;
        }

        private void ProductsListView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (CurrentUser.IsAdmin && ProductsListView.SelectedItem is Product)
            {
                EditProductButton_Click(sender, e);
            }
        }

        private void AddProductButton_Click(object sender, RoutedEventArgs e)
        {
            if (_editWindowInstance != null)
            {
                MessageBox.Show("Окно редактирования уже открыто. Закройте его перед открытием нового.",
                    "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                _editWindowInstance.Activate();
                return;
            }

            _editWindowInstance = new ProductEditWindow(_context);
            _editWindowInstance.Closed += (s, args) => _editWindowInstance = null;

            if (_editWindowInstance.ShowDialog() == true)
            {
                _ = LoadProductsAsync();
            }
        }

        private void EditProductButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProductsListView.SelectedItem is not Product product) return;

            if (_editWindowInstance != null)
            {
                MessageBox.Show("Окно редактирования уже открыто. Закройте его перед открытием нового.",
                    "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                _editWindowInstance.Activate();
                return;
            }

            _editWindowInstance = new ProductEditWindow(_context, product);
            _editWindowInstance.Closed += (s, args) => _editWindowInstance = null;

            if (_editWindowInstance.ShowDialog() == true)
            {
                _ = LoadProductsAsync();
            }
        }

        private async void DeleteProductButton_Click(object sender, RoutedEventArgs e)
        {
            if (ProductsListView.SelectedItem is not Product product) return;

            var hasOrders = await _context.Orders.AnyAsync(o => o.OrderArticleNumber == product.ArticleNumber);
            if (hasOrders)
            {
                MessageBox.Show("Невозможно удалить товар, так как он присутствует в заказах.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var result = MessageBox.Show(
                $"Вы уверены, что хотите удалить товар '{product.Name}'?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    if (!string.IsNullOrEmpty(product.Photo) && product.Photo != "picture.png")
                    {
                        var imagePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Данные", "Модуль 1", "import", product.Photo);
                        if (File.Exists(imagePath))
                        {
                            try { File.Delete(imagePath); } catch { }
                        }
                    }

                    _context.Products.Remove(product);
                    await _context.SaveChangesAsync();
                    await LoadProductsAsync();

                    MessageBox.Show("Товар успешно удален", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления товара: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void OrdersButton_Click(object sender, RoutedEventArgs e)
        {
            var ordersWindow = new OrdersWindow();
            ordersWindow.ShowDialog();
        }

        private async void ImportButton_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                ImportButton.IsEnabled = false;
                ImportButton.Content = "Импорт...";

                var importPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Данные", "Модуль 1", "import");

                if (!Directory.Exists(importPath))
                {
                    MessageBox.Show($"Папка импорта не найдена: {importPath}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var result = await _importService.ImportAllDataAsync(importPath);

                if (result)
                {
                    MessageBox.Show("Данные успешно импортированы!", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    await LoadProductsAsync();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка импорта: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                ImportButton.IsEnabled = true;
                ImportButton.Content = "Импорт";
            }
        }

        private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void SortComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void SupplierFilterComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFilters();
        }

        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            SearchTextBox.Text = "";
            SortComboBox.SelectedIndex = -1;
            SupplierFilterComboBox.SelectedIndex = 0;
            ApplyFilters();
        }

        private void LogoutButton_Click(object sender, RoutedEventArgs e)
        {
            CurrentUser.Logout();
            var loginWindow = new LoginWindow();
            loginWindow.Show();
            Close();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            _context?.Dispose();
            base.OnClosing(e);
        }
    }
}