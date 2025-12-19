using System.Windows;
using Microsoft.EntityFrameworkCore;
using ShoeStoreApp.Data;
using ShoeStoreApp.Models;

namespace ShoeStoreApp
{
    public partial class OrderEditWindow : Window
    {
        private readonly ShoeStoreDbContext _context;
        private Order? _order;
        private readonly bool _isEditMode;

        public Order? EditedOrder { get; private set; }

        public OrderEditWindow(ShoeStoreDbContext context, Order? order = null)
        {
            InitializeComponent();
            _context = context;
            _order = order;
            _isEditMode = order != null;

            Loaded += OrderEditWindow_Loaded;
        }

        private async void OrderEditWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadComboBoxData();

            if (_isEditMode && _order != null)
            {
                TitleTextBlock.Text = "Редактирование заказа";
                LoadOrderData();
            }
            else
            {
                TitleTextBlock.Text = "Добавление заказа";
                OrderIDTextBox.Text = "(автоматически)";
                OrderDatePicker.SelectedDate = DateTime.Now;
                DeliveryDatePicker.SelectedDate = DateTime.Now.AddDays(3);
                CodeTextBox.Text = new Random().Next(100, 999).ToString();
                StatusComboBox.SelectedIndex = 0;
            }
        }

        private async Task LoadComboBoxData()
        {
            var products = await _context.Products
                .OrderBy(p => p.Name)
                .ToListAsync();

            var productsWithDisplay = products.Select(p => new
            {
                Product = p,
                DisplayText = $"{p.ArticleNumber} - {p.Name}"
            }).ToList();

            ProductComboBox.ItemsSource = productsWithDisplay;

            var pickupPoints = await _context.PickupPoints
                .OrderBy(p => p.City)
                .ToListAsync();

            PickupPointComboBox.ItemsSource = pickupPoints;

            var clients = await _context.Users
                .Where(u => u.UserRole == 1)
                .OrderBy(u => u.UserSurname)
                .ToListAsync();

            var clientsWithDisplay = new List<object> { new { UserID = (int?)null, FullName = "(Без клиента)" } };
            clientsWithDisplay.AddRange(clients.Select(c => new
            {
                UserID = (int?)c.UserID,
                FullName = $"{c.UserSurname} {c.UserName} {c.UserPatronymic}"
            }));

            ClientComboBox.ItemsSource = clientsWithDisplay;
            ClientComboBox.SelectedIndex = 0;
        }

        private void LoadOrderData()
        {
            if (_order == null) return;

            OrderIDTextBox.Text = _order.OrderID.ToString();
            OrderDatePicker.SelectedDate = _order.OrderDate;
            DeliveryDatePicker.SelectedDate = _order.OrderDeliveryDate;
            CodeTextBox.Text = _order.OrderCode.ToString();

            var productItem = ProductComboBox.Items.Cast<dynamic>()
                .FirstOrDefault(p => p.Product.ArticleNumber == _order.OrderArticleNumber);
            if (productItem != null)
                ProductComboBox.SelectedItem = productItem;

            var pickupPoint = PickupPointComboBox.Items.Cast<PickupPoint>()
                .FirstOrDefault(p => p.PickupPointID == _order.OrderPickupPoint);
            if (pickupPoint != null)
                PickupPointComboBox.SelectedItem = pickupPoint;

            var clientItem = ClientComboBox.Items.Cast<dynamic>()
                .FirstOrDefault(c => c.UserID == _order.OrderClientID);
            if (clientItem != null)
                ClientComboBox.SelectedItem = clientItem;

            foreach (var item in StatusComboBox.Items.Cast<System.Windows.Controls.ComboBoxItem>())
            {
                if (item.Content.ToString() == _order.OrderStatus)
                {
                    StatusComboBox.SelectedItem = item;
                    break;
                }
            }
        }

        private async void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            ErrorTextBlock.Visibility = Visibility.Collapsed;

            if (!ValidateInput())
                return;

            try
            {
                var selectedProduct = (dynamic)ProductComboBox.SelectedItem;
                var product = selectedProduct.Product as Product;

                var pickupPoint = PickupPointComboBox.SelectedItem as PickupPoint;
                var selectedClient = (dynamic)ClientComboBox.SelectedItem;
                var clientId = (int?)selectedClient.UserID;

                var status = (StatusComboBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Content.ToString() ?? "Новый";
                var orderDate = OrderDatePicker.SelectedDate ?? DateTime.Now;
                var deliveryDate = DeliveryDatePicker.SelectedDate ?? DateTime.Now.AddDays(3);
                var code = int.Parse(CodeTextBox.Text);

                if (_isEditMode && _order != null)
                {
                    _order.OrderArticleNumber = product.ArticleNumber;
                    _order.OrderDate = orderDate;
                    _order.OrderDeliveryDate = deliveryDate;
                    _order.OrderPickupPoint = pickupPoint.PickupPointID;
                    _order.OrderClientID = clientId;
                    _order.OrderCode = code;
                    _order.OrderStatus = status;

                    EditedOrder = _order;
                }
                else
                {
                    _order = new Order
                    {
                        OrderArticleNumber = product.ArticleNumber,
                        OrderDate = orderDate,
                        OrderDeliveryDate = deliveryDate,
                        OrderPickupPoint = pickupPoint.PickupPointID,
                        OrderClientID = clientId,
                        OrderCode = code,
                        OrderStatus = status
                    };

                    _context.Orders.Add(_order);
                    EditedOrder = _order;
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

        private bool ValidateInput()
        {
            if (ProductComboBox.SelectedItem == null)
            {
                ShowError("Выберите товар");
                return false;
            }

            if (StatusComboBox.SelectedItem == null)
            {
                ShowError("Выберите статус заказа");
                return false;
            }

            if (PickupPointComboBox.SelectedItem == null)
            {
                ShowError("Выберите пункт выдачи");
                return false;
            }

            if (OrderDatePicker.SelectedDate == null)
            {
                ShowError("Выберите дату заказа");
                return false;
            }

            if (DeliveryDatePicker.SelectedDate == null)
            {
                ShowError("Выберите дату доставки");
                return false;
            }

            if (DeliveryDatePicker.SelectedDate < OrderDatePicker.SelectedDate)
            {
                ShowError("Дата доставки не может быть раньше даты заказа");
                return false;
            }

            if (!int.TryParse(CodeTextBox.Text.Trim(), out var code) || code < 100 || code > 999)
            {
                ShowError("Введите корректный код выдачи (3 цифры)");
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