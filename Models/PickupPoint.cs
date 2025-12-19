using System.ComponentModel.DataAnnotations;

namespace ShoeStoreApp.Models
{
    public class PickupPoint
    {
        [Key]
        public int PickupPointID { get; set; }

        [Required]
        public int Index { get; set; }

        [Required]
        [MaxLength(100)]
        public string City { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Street { get; set; } = string.Empty;

        [MaxLength(20)]
        public string? HouseNumber { get; set; }

        public ICollection<Order> Orders { get; set; } = new List<Order>();

        public string FullAddress => $"{Index}, г. {City}, ул. {Street}{(string.IsNullOrEmpty(HouseNumber) ? "" : ", д. " + HouseNumber)}";
    }
}
