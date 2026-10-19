using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("request_approval")]
    public class RequestApprovals
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]

        public int ApprovalId { get; set; }
        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public string? ApprovalDisplayId { get; set; }

        public int RequestId { get; set; }
        public int? DeliveryId { get; set; }

        public string? Stage { get; set; }
        public string? Status { get; set; }

        public int? ApproverId { get; set; }
        public string? ApproverName { get; set; }
        public string? Remarks { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public int ApprovalOrder { get; set; }
        public int RequesterEmployeeId { get; set; }
        public int FromBranchId { get; set; }
        public int ToBranchId { get; set; }

        [ForeignKey("RequestId")]
        public Requests? Request { get; set; }
        [ForeignKey("DeliveryId")]
        public Delivery? Delivery { get; set; }

        [ForeignKey("ApproverId")]
        public virtual AccountProfiles? ApproverIdForeign { get; set; }
    }
}
