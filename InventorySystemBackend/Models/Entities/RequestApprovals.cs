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

        public string? Stage { get; set; }
        public string? Status { get; set; }

        public int? ApproverId { get; set; }
        public string? Remarks { get; set; }
        public DateTime? ApprovedAt { get; set; }
        public int ApprovalOrder { get; set; }

        [ForeignKey("request_id")]
        public Requests? Request { get; set; }

        [ForeignKey("approver_id")]
        public virtual EmployeeProfiles? ApproverIdForeign { get; set; }
    }
}
