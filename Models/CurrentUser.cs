namespace ShoeStoreApp.Models
{
    public static class CurrentUser
    {
        public static User? User { get; set; }
        public static bool IsGuest { get; set; }

        public static string RoleName => User?.UserRole switch
        {
            1 => "Клиент",
            2 => "Менеджер",
            3 => "Администратор",
            _ => "Гость"
        };

        public static bool IsClient => User?.UserRole == 1;
        public static bool IsManager => User?.UserRole == 2;
        public static bool IsAdmin => User?.UserRole == 3;

        public static void Logout()
        {
            User = null;
            IsGuest = false;
        }
    }
}
