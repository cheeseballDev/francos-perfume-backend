using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("sales_order_detail")]
    public class SalesOrderDetail
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int SalesOrderDetailId { get; set; }
        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public string? SalesOrderDetailDisplayId { get; set; }
        public int SalesOrderId { get; set; }
        public int ProductId { get; set; }

        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }

        [ForeignKey("product_id")]
        public virtual Products? Products { get; set; }
        [ForeignKey("sales_order_id")]
        public virtual SalesOrder? Sales { get; set; }
    }
}