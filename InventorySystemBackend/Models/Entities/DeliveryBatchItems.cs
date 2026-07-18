using InventorySystemBackend.Models.Entities;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("delivery_batch_items")]
    public class DeliveryBatchItems
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int DeliveryBatchId { get; set; }

        public int DeliveryItemId { get; set; }

        public int BatchItemId { get; set; }

        public int Quantity { get; set; }

        [ForeignKey("delivery_item_id")]
        public virtual DeliveryItems? DeliveryItems { get; set; }

        [ForeignKey("batch_item_id")]
        public virtual InventoryBatchItems? InventoryBatchItems { get; set; }
    }
}
