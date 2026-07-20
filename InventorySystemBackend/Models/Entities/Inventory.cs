using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.RegularExpressions;

namespace InventorySystemBackend.Models.Entities
{
    [Table("inventory")]
    public class Inventory
    {
        public int ProductId { get; set; }
        public int BranchId { get; set; }
        //public int product_qty { get; set; }
        //quantity will now be based on the sum of all batch items within different batches
        //tangina galing talaga ng autofill

        [ForeignKey("ProductId")]
        public virtual Products? Products { get; set; }
        [ForeignKey("BranchId")]
        public virtual Branches? Branch { get; set; }
    }
}