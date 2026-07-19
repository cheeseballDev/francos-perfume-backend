using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("employee_authentication")]
    public class EmployeeAuths
    {
        [Key]
        public int AuthId { get; set; }

        public int EmployeeId { get; set; }

        public required string Email { get; set; }
        public string? PasswordHash { get; set; }
        public required string EmployeeRole { get; set; }

        public required string AuthProvider { get; set; } = "local";
        public string? ProviderId { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;    
        public required string PasswordStatus { get; set; }
        public required string AccountStatus { get; set; }
        [ForeignKey("employee_id")]
        public EmployeeProfiles? Employee { get; set; }
    }
}