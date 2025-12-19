using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShoeStoreApp.Models
{
    public class Order
    {
        [Key]
        public int OrderID { get; set; }

        [Required]
        public string OrderArticleNumber { get; set; } = string.Empty;

        [ForeignKey("OrderArticleNumber")]
        public Product? Product { get; set; }

        public DateTime OrderDate { get; set; }

        public DateTime OrderDeliveryDate { get; set; }

        [Required]
        public int OrderPickupPoint { get; set; }

        [ForeignKey("OrderPickupPoint")]
        public PickupPoint? PickupPoint { get; set; }

        public int? OrderClientID { get; set; }

        [ForeignKey("OrderClientID")]
        public User? Client { get; set; }

        public int OrderCode { get; set; }

        [Required]
        [MaxLength(50)]
        public string OrderStatus { get; set; } = string.Empty;
    }
}
