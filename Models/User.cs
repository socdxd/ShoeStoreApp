using System.ComponentModel.DataAnnotations;

namespace ShoeStoreApp.Models
{
    public class User
    {
        [Key]
        public int UserID { get; set; }

        [Required]
        [MaxLength(100)]
        public string UserSurname { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string UserName { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string UserPatronymic { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        public string UserLogin { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string UserPassword { get; set; } = string.Empty;

        [Required]
        public int UserRole { get; set; }

        public ICollection<Order> Orders { get; set; } = new List<Order>();
    }
}
