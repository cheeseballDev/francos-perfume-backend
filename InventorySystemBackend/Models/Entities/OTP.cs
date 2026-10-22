using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("otp")]
    public class OTP
    {
        [Key]
        public int OtpId { get; set; }
        public int EmployeeId { get; set; }
        public required string OtpCode { get; set; }
        public DateTime Expiry { get; set; }
        public bool IsUsed { get; set; } = false;
        public int Attempts { get; set; } = 0;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        [ForeignKey("EmployeeId")]
        public AccountProfiles? Employee { get; set; }
    }
}
