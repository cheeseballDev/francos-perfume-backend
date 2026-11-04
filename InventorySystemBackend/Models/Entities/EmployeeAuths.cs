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
        public string? EmployeeRole { get; set; }
        public string? ProviderId { get; set; }
        public string? FcmToken{ get; set; }
        public int TokenVersion { get; set; } = 1;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;    
        public string? PasswordStatus { get; set; }
        public string? AccountStatus { get; set; }
        [ForeignKey("EmployeeId")]
        public AccountProfiles? Employee { get; set; }
    }
}