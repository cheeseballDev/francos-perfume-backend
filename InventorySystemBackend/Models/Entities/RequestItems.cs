using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("request_items")]
    public class RequestItems
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int RequestItemId { get; set; }
        public int RequestId { get; set; }
        public int ProductId { get; set; }
        public int RequestedQty { get; set; }
        public int ReceivedQty { get; set; }

        public string? ItemStatus { get; set; }

        public string? Remarks { get; set; }

        [ForeignKey("request_id")]
        public virtual Requests? Request { get; set; }

        [ForeignKey("product_id")]
        public virtual Products? Product { get; set; }
    }
}