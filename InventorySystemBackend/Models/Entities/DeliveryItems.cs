using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("delivery_items")]
    public class DeliveryItems
    {
        [Key]
        [Column("delivery_item_id")]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int DeliveryitemId { get; set; }

        public int DeliveryId { get; set; }

        public int ProductId { get; set; }

        public int Quantity { get; set; }

        public string? Status { get; set; }

        [ForeignKey("DeliveryId")]
        public virtual Delivery? Delivery { get; set; }

        [ForeignKey("ProductId")]
        public virtual Products? Product { get; set; }
        public virtual ICollection<DeliveryBatchItems> DeliveryBatchItems { get; set; } = new List<DeliveryBatchItems>();
    }
}