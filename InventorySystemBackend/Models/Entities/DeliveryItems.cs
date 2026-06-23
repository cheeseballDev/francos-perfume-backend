using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("delivery_items")]
    public class DeliveryItems
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int delivery_item_id { get; set; }

        public int delivery_id { get; set; }

        public int product_id { get; set; }

        public int quantity { get; set; }

        public string status { get; set; }

        [ForeignKey("delivery_id")]
        public virtual Delivery Delivery { get; set; }

        [ForeignKey("product_id")]
        public virtual Products Product { get; set; }
        public virtual ICollection<DeliveryBatchItems> DeliveryBatchItems { get; set; } = new List<DeliveryBatchItems>();
    }
}