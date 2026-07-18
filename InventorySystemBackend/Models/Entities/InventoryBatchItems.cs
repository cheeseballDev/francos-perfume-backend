using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("inventory_batch_items")]
    public class InventoryBatchItems
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]

        public int BatchItemId { get; set; }

        public int BatchId { get; set; }

        public int ProductId { get; set; }

        public int Quantity { get; set; }
        public DateTime CreatedAt { get; set; }

        [ForeignKey("batch_id")]
        public virtual InventoryBatch? InventoryBatch { get; set; }

        [ForeignKey("product_id")]
        public virtual Products? Product { get; set; }
    }
}