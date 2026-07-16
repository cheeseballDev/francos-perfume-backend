using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("delivery")]
    public class Delivery
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int DeliveryId { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public string? DeliveryDisplayId { get; set; }

        public int ProductId { get; set; }

        public int FromBranchId { get; set; }
        public int ToBranchId { get; set; }
        public string? FromBranch { get; set; }
        public string? ToBranch { get; set; }  
        public string? DeliveryStatus { get; set; }

        public DateTime CreatedAt { get; set; }

        public int RequestId { get; set; }
        public string? RequestMessage { get; set; }

        [ForeignKey("product_id")]
        public virtual Products? Product { get; set; }

        [ForeignKey("from_branch_id")]
        public virtual Branches? FromBranchForeign { get; set; }

        [ForeignKey("to_branch_id")]
        public virtual Branches? ToBranchForeign { get; set; }

        [ForeignKey("request_id")]
        public virtual Requests? Request { get; set; }
        public virtual ICollection<DeliveryItems> DeliveryItems { get; set; } = new List<DeliveryItems>();

    }
}