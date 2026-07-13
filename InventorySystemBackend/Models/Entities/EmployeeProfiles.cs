using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("employee_profile")]
    public class EmployeeProfiles
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int employee_id { get; set; }

        public string? first_name { get; set; }
        public string? last_name { get; set; }
        public string? middle_name { get; set; }
        public string? branch_display_id { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public string? employee_display_id { get; set; }

        public int branch_id { get; set; }
        public required string employee_full_name { get; set; }

        public required string contact_number { get; set; }
        public required string address { get; set; }

        public required string employee_shift { get; set; }

        public DateTime account_created { get; set; } = DateTime.UtcNow;
        public string? employee_image_url { get; set; }

        [ForeignKey("branch_id")]
        public virtual Branches Branch { get; set; }
        public EmployeeAuths EmployeeAuths { get; set; }
    }
}