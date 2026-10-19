using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("inventory_batch")]

    public class InventoryBatch
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int BatchId { get; set; }
        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public string? BatchDisplayId { get; set; }
        public int BranchId { get; set; }

        public DateTime CreatedAt { get; set; }
        public int? DeliveryId { get; set; }
        public DateTime? ExpiryDate { get; set; }

        [ForeignKey("DeliveryId")]
        public virtual Delivery? Delivery { get; set; }

        [ForeignKey("BranchId")]
        public virtual Branches? Branch { get; set; }
    }
}
