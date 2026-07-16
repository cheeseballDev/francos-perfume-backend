using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("request_approval")]
    public class RequestApprovals
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]

        public int approval_id { get; set; }
        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public string approval_display_id { get; set; }

        public int request_id { get; set; }

        public string stage { get; set; }
        public string status { get; set; }

        public int? approver_id { get; set; }
        public string? remarks { get; set; }
        public DateTime? approved_at { get; set; }
        public int approval_order { get; set; }

        [ForeignKey("request_id")]
        public Requests Request { get; set; }
        [ForeignKey("approver_id")]
        public virtual EmployeeProfiles? ApproverId { get; set; }
    }
}
