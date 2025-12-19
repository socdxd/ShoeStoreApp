using System.Windows;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using ShoeStoreApp.Data;
using ShoeStoreApp.Models;

namespace ShoeStoreApp
{
    public partial class OrdersWindow : Window
    {
        private readonly ShoeStoreDbContext _context;

        public OrdersWindow()
        {
            InitializeComponent();
            _context = new ShoeStoreDbContext();

            UpdateUIForUserRole();
            Loaded += OrdersWindow_Loaded;
        }

        private void UpdateUIForUserRole()
        {
            bool isAdmin = CurrentUser.IsAdmin;

            AddOrderButton.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
            HintText.Visibility = isAdmin ? Visibility.Visible : Visibility.Collapsed;
        }

        private async void OrdersWindow_Loaded(object sender, RoutedEventArgs e)
        {
            await LoadOrdersAsync();
        }

        private async Task LoadOrdersAsync()
        {
            try
            {
                var orders = await _context.Orders
                    .Include(o => o.Product)
                    .Include(o => o.PickupPoint)
                    .Include(o => o.Client)
                    .OrderByDescending(o => o.OrderDate)
                    .ToListAsync();

                OrdersListView.ItemsSource = orders;
                StatusTextBlock.Text = $"Всего заказов: {orders.Count}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки заказов: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void AddOrderButton_Click(object sender, RoutedEventArgs e)
        {
            var editWindow = new OrderEditWindow(_context);
            if (editWindow.ShowDialog() == true)
            {
                _ = LoadOrdersAsync();
            }
        }

        private async void OrdersListView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (!CurrentUser.IsAdmin) return;

            if (OrdersListView.SelectedItem is Order order)
            {
                var editWindow = new OrderEditWindow(_context, order);
                if (editWindow.ShowDialog() == true)
                {
                    await LoadOrdersAsync();
                }
            }
        }

        private async void DeleteOrderButton_Click(object sender, RoutedEventArgs e)
        {
            if (!CurrentUser.IsAdmin) return;

            if (sender is not System.Windows.Controls.Button button || button.Tag is not Order order)
                return;

            var result = MessageBox.Show(
                $"Вы уверены, что хотите удалить заказ №{order.OrderID}?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    _context.Orders.Remove(order);
                    await _context.SaveChangesAsync();
                    await LoadOrdersAsync();

                    MessageBox.Show("Заказ успешно удален", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка удаления заказа: {ex.Message}", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            _context?.Dispose();
            base.OnClosed(e);
        }
    }
}