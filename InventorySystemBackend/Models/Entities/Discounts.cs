using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("discounts")]
    public class Discounts
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int DiscountId { get; set; }
        public required string DiscountName { get; set; }
        public decimal DiscountPercent { get; set; }
        public decimal DiscountAmount { get; set; }
        public required string DiscountStatus { get; set; }
        public required string DiscountPrefix { get; set; }
        public required string DiscountType { get; set; }
        public DateTime DiscountCreated { get; set; } = DateTime.UtcNow;
    }
}
