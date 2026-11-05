using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("product_replacement")]
    public class ProductReplacement
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ReplacementId { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public string? ReplacementDisplayId { get; set; }

        public int SalesOrderId { get; set; }
        public int SalesOrderDetailId { get; set; }
        public int BranchId { get; set; }
        public int OriginalProductId { get; set; }
        public int ReplacementProductId { get; set; }
        public int Quantity { get; set; }
        public decimal OriginalUnitPrice { get; set; }
        public decimal ReplacementUnitPrice { get; set; }
        public decimal PriceDifference { get; set; }
        public int? UpgradeSalesOrderId { get; set; }
        public required string Reason { get; set; }
        public required string ReturnedItemAction { get; set; }
        public string? Remarks { get; set; }
        public int ProcessedBy { get; set; }
        public DateTime ReplacedAt { get; set; } = DateTime.UtcNow;

        [ForeignKey("SalesOrderId")]
        public virtual SalesOrder? SalesOrder { get; set; }

        [ForeignKey("SalesOrderDetailId")]
        public virtual SalesOrderDetail? SalesOrderDetail { get; set; }

        [ForeignKey("UpgradeSalesOrderId")]
        public virtual SalesOrder? UpgradeSalesOrder { get; set; }

        [ForeignKey("BranchId")]
        public virtual Branches? Branch { get; set; }

        [ForeignKey("OriginalProductId")]
        public virtual Products? OriginalProduct { get; set; }

        [ForeignKey("ReplacementProductId")]
        public virtual Products? ReplacementProduct { get; set; }

        [ForeignKey("ProcessedBy")]
        public virtual AccountProfiles? Employee { get; set; }
    }
}
