using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("sales_order")]
    public class SalesOrder
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int SalesOrderId { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public string? SalesOrderDisplayId { get; set; }

        public int EmployeeId { get; set; }
        public int BranchId { get; set; }

        public decimal TotalAmount { get; set; }
        public DateTime SalesTimestamp { get; set; } = DateTime.UtcNow;
        public virtual ICollection<SalesOrderDetail> Items { get; set; } = new List<SalesOrderDetail>();
        public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();

        [ForeignKey("employee_id")]
        public EmployeeProfiles? Employee { get; set; }
        [ForeignKey("branch_id")]
        public Branches? Branch { get; set; }
    }
}