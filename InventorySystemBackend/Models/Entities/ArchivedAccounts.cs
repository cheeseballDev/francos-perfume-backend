using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("archive_accounts")]
    public class ArchivedAccounts
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int AccountArchiveId { get; set; }
        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]

        public string? AccountArchiveDisplayId { get; set; }

        public int EmployeeId { get; set; }
        public required string EmployeeDisplayId { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? MiddleName { get; set; }

        public required string Email { get; set; }

        public required string EmployeeRole { get; set; }

        public int BranchId { get; set; }
        public required string BranchLocation { get; set; }
        public required string ArchivedBy { get; set; }

        public DateTime DateArchived { get; set; } = DateTime.UtcNow;

    }
}