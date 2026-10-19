using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.DTOs.AuditLogDTOs
{
    public class AuditLogDisplayDTO
    {
        public int LogId { get; set; }
        public string? LogDisplayId { get; set; }

        public string? EmployeeDisplayId { get; set; }
        public string? EmployeeName { get; set; }
        public string? BranchLocation { get; set; }

        public string? LogAction { get; set; }
        public string? LogModule { get; set; }

        public DateTime LogTimestamp { get; set; }
    }
}
