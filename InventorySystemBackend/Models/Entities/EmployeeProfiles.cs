using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("employee_profile")]
    public class EmployeeProfiles
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int EmployeeId { get; set; }

        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? MiddleName { get; set; }
        public string? BranchDisplayId { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public string? EmployeeDisplayId { get; set; }

        public int BranchId { get; set; }
        public required string EmployeeFullName { get; set; }

        public required string ContactNumber { get; set; }
        public required string Address { get; set; }

        public required string EmployeeShift { get; set; }

        public DateTime AccountCreated { get; set; } = DateTime.UtcNow;
        public string? EmployeeImageUrl { get; set; }

        [ForeignKey("branch_id")]
        public virtual Branches? Branch { get; set; }
        public EmployeeAuths? EmployeeAuths { get; set; }
    }
}