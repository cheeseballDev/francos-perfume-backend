using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("otp")]
    public class OTP
    {
        [Key]
        public int otp_id { get; set; }
        public int employee_id { get; set; }
        public required string otp_code { get; set; }
        public DateTime expiry { get; set; }
        public bool is_used { get; set; } = false;
        public DateTime created_at { get; set; } = DateTime.UtcNow;
        [ForeignKey("employee_id")]
        public EmployeeProfiles Employee { get; set; }
    }
}
