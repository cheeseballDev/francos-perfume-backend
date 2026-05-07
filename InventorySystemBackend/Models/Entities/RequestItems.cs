using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("request_items")]
    public class RequestItems
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int request_item_id { get; set; }

        public int request_id { get; set; }
        public int product_id { get; set; }

        public int requested_qty { get; set; }
        public int received_qty { get; set; }

        public string item_status { get; set; }

        public string? remarks { get; set; }

        [ForeignKey("request_id")]
        public virtual Requests Request { get; set; }

        [ForeignKey("product_id")]
        public virtual Products Product { get; set; }
    }
}