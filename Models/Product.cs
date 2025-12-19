using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ShoeStoreApp.Models
{
    public class Product
    {
        [Key]
        public string ArticleNumber { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(1000)]
        public string Description { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Category { get; set; } = string.Empty;

        [MaxLength(500)]
        public string? Photo { get; set; }

        [Required]
        [MaxLength(100)]
        public string Manufacturer { get; set; } = string.Empty;

        [Required]
        [MaxLength(100)]
        public string Supplier { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal Cost { get; set; }

        public byte? DiscountAmount { get; set; }

        public int QuantityInStock { get; set; }

        [MaxLength(500)]
        public string? Status { get; set; }

        [NotMapped]
        public decimal DiscountedPrice => DiscountAmount.HasValue
            ? Cost * (1 - DiscountAmount.Value / 100m)
            : Cost;
    }
}