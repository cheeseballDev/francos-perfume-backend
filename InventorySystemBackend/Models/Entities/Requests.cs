using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("request")]
    public class Requests
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int request_id { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public string request_display_id { get; set; }

        public int from_branch_id { get; set; }
        public int to_branch_id { get; set; }
        public string from_branch_name { get; set; }
        public string to_branch_name { get; set; }

        public int employee_id { get; set; }

        public string request_status { get; set; }

        public string request_message { get; set; }

        public DateTime request_date_submitted { get; set; }
        public string? request_comment { get; set; }

        [ForeignKey("branch_id")]
        public virtual Branches FromBranch { get; set; }

        [ForeignKey("delivered_to_branch_id")]
        public virtual Branches ToBranch { get; set; }

        [ForeignKey("employee_id")]
        public virtual EmployeeProfiles Employee { get; set; }

        public virtual ICollection<RequestItems> RequestItems { get; set; }
        public virtual ICollection<RequestApprovals> RequestApprovals { get; set; } = new List<RequestApprovals>();
    }
}