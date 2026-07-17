using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("archive_products")]
    public class ArchivedProducts
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ProductArchiveId { get; set; }
        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]

        public string? ProductArchiveDisplayId { get; set; }

        public int ProductId { get; set; }
        public required string ProductDisplayId { get; set; }

        public required string ProductName { get; set; }

        public required string ProductType { get; set; }
            
        public required string ProductGender { get; set; }

        public required string ProductBarcode { get; set; }

        public required string ArchivedBy { get; set; }

        public DateTime DateArchived { get; set; } = DateTime.UtcNow;
    }
}