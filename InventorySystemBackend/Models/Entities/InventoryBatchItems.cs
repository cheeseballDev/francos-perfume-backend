using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("inventory_batch_items")]
    public class InventoryBatchItems
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int batch_item_id { get; set; }

        public int batch_id { get; set; }

        public int product_id { get; set; }

        public int quantity { get; set; }

        public DateTime? expiry_date { get; set; }

        public DateTime created_at { get; set; }

        [ForeignKey("batch_id")]
        public virtual InventoryBatch InventoryBatch { get; set; }

        [ForeignKey("product_id")]
        public virtual Products Product { get; set; }
    }
}