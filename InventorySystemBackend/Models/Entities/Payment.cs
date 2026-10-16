using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("payment")]
    public class Payment
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int PaymentId { get; set; }
        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public string? PaymentDisplayId { get; set; }
        public int SalesOrderId { get; set; }
        public DateTime PaymentDate { get; set; } = DateTime.UtcNow;
        public decimal AmountPaid { get; set; }
        public decimal ChangeAmount { get; set; }
        public string? DiscountName { get; set; }
        public string? DiscountType { get; set; }
        public string? DiscountAmount { get; set; }
        public string? DiscountPercent { get; set; }
        public required string PaymentMethod { get; set; }
        public string? ReferenceNumber { get; set; }
        [ForeignKey("SalesOrderId")]
        public virtual SalesOrder? Sales { get; set; }
    }
}
