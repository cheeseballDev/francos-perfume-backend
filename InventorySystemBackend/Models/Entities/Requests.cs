using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("request")]
    public class Requests
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int RequestId { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public string? RequestDisplayId { get; set; }

        public int FromBranchId { get; set; }
        public int ToBranchId { get; set; }
        public string? FromBranchName { get; set; }
        public string? ToBranchName { get; set; }

        public int EmployeeId { get; set; }

        public string? RequestStatus { get; set; }

        public string? RequestMessage { get; set; }

        public DateTime RequestDateSubmitted { get; set; }
        public string? RequestComment { get; set; }

        [ForeignKey("from_branch_id")]
        public virtual Branches? FromBranch { get; set; }

        [ForeignKey("to_branch_id")]
        public virtual Branches? ToBranch { get; set; }

        [ForeignKey("employee_id")]
        public virtual EmployeeProfiles? Employee { get; set; }

        public virtual ICollection<RequestItems> RequestItems { get; set; } = new List<RequestItems>();
        public virtual ICollection<RequestApprovals> RequestApprovals { get; set; } = new List<RequestApprovals>();
    }
}