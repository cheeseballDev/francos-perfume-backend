using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.RegularExpressions;

namespace InventorySystemBackend.Models.Entities
{
    [Table("inventory")]
    public class Inventory
    {
        public int product_id { get; set; }
        public int branch_id { get; set; }
        //public int product_qty { get; set; }
        //quantity will now be based on the sum of all batch items within different batches
        //tangina galing talaga ng autofill

        [ForeignKey("product_id")]
        public virtual Products Products { get; set; }
        [ForeignKey("branch_id")]
        public virtual Branches Branch { get; set; }
        public virtual ICollection<InventoryBatch> InventoryBatch { get; set; }
    }
}