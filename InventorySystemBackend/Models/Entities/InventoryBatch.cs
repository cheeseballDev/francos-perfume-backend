using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    public class InventoryBatch
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int batch_id { get; set; }
        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public string? batch_display_id { get; set; }
        public int branch_id { get; set; }

        public DateTime created_at { get; set; }
        public int? delivery_id { get; set; }

        [ForeignKey("delivery_id")]
        public virtual Delivery Delivery { get; set; }

        [ForeignKey("branch_id")]
        public virtual Branches Branch { get; set; }
        public virtual ICollection<InventoryBatchItems> InventoryBatchItems { get; set; }
    }
}
