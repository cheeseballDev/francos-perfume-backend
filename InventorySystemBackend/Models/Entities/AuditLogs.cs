using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("audit_log")]
    public class AuditLogs
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int LogId { get; set; }
        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public string? LogDisplayId { get; set; }

        public string? EmployeeDisplayId { get; set; }
        public string? EmployeeName { get; set; }
        public string? BranchLocation { get; set; }

        public required string LogAction { get; set; }
        public required string LogModule { get; set; }

        public DateTime LogTimestamp { get; set; } = DateTime.UtcNow;
    }
}