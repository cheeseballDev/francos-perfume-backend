using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("branch")]
    public class Branches
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int BranchId { get; set; }
        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public required string BranchDisplayId { get; set; }
        public required string BranchLocation { get; set; }
        public required string BranchStatus { get; set; }
        public Boolean IsWarehouse { get; set; }
        //public ICollection<Branches> Branch { get; set; } = new List<Branches>();
    }
}