using System.Windows;
using System.Windows.Input;
using Microsoft.EntityFrameworkCore;
using ShoeStoreApp.Data;
using ShoeStoreApp.Models;

namespace ShoeStoreApp
{
    public partial class LoginWindow : Window
    {
        private readonly ShoeStoreDbContext _context;
        public string LogoPath => "Icon.png";

        public LoginWindow()
        {
            InitializeComponent();
            _context = new ShoeStoreDbContext();

            DataContext = this;

            PasswordBox.KeyDown += PasswordBox_KeyDown;
            LoginTextBox.KeyDown += LoginTextBox_KeyDown;
        }

        private void LoginTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                PasswordBox.Focus();
            }
        }

        private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                LoginButton_Click(sender, e);
            }
        }

        private async void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            ErrorTextBlock.Visibility = Visibility.Collapsed;

            var login = LoginTextBox.Text.Trim();
            var password = PasswordBox.Password;

            if (string.IsNullOrEmpty(login) || string.IsNullOrEmpty(password))
            {
                ShowError("Пожалуйста, введите логин и пароль");
                return;
            }

            try
            {
                LoginButton.IsEnabled = false;
                LoginButton.Content = "Вход...";

                // Ensure database is created
                await _context.Database.EnsureCreatedAsync();

                // Check if database is empty and create default admin
                var userCount = await _context.Users.CountAsync();
                if (userCount == 0 && login == "admin" && password == "admin")
                {
                    var defaultAdmin = new User
                    {
                        UserSurname = "Админ",
                        UserName = "Тест",
                        UserPatronymic = "",
                        UserLogin = "admin",
                        UserPassword = "admin",
                        UserRole = 3
                    };
                    _context.Users.Add(defaultAdmin);
                    await _context.SaveChangesAsync();

                    MessageBox.Show("Создан администратор по умолчанию.\nВы вошли как администратор.\n\nИспользуйте кнопку 'Импорт данных' для загрузки пользователей из Excel.",
                        "Первый запуск", MessageBoxButton.OK, MessageBoxImage.Information);
                }

                var user = await _context.Users
                    .FirstOrDefaultAsync(u => u.UserLogin == login && u.UserPassword == password);

                if (user == null)
                {
                    ShowError("Неверный логин или пароль");
                    return;
                }

                CurrentUser.User = user;
                CurrentUser.IsGuest = false;

                OpenMainWindow();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при входе: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                LoginButton.IsEnabled = true;
                LoginButton.Content = "Войти";
            }
        }

        private void GuestButton_Click(object sender, RoutedEventArgs e)
        {
            CurrentUser.User = null;
            CurrentUser.IsGuest = true;

            OpenMainWindow();
        }

        private void OpenMainWindow()
        {
            var mainWindow = new MainWindow();
            mainWindow.Show();
            this.Close();
        }

        private void ShowError(string message)
        {
            ErrorTextBlock.Text = message;
            ErrorTextBlock.Visibility = Visibility.Visible;
        }

        protected override void OnClosed(EventArgs e)
        {
            _context?.Dispose();
            base.OnClosed(e);
        }
    }
}
