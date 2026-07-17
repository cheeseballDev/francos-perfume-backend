using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventorySystemBackend.Models.Entities
{
    [Table("products")]

    public class Products
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int ProductId { get; set; }
        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        public string? ProductDisplayId { get; set; }
        public required string ProductName { get; set; }
        public required string ProductType { get; set; } 
        public string? ProductGender { get; set; }
        public DateTime ProductDateCreated { get; set; } = DateTime.UtcNow;
        public string? ProductBarcode { get; set; }
        public required string ProductStatus { get; set; }
        public string? ProductDescription {  get; set; }
        public decimal ProductPrice { get; set; }
        public string? ProductImageUrl { get; set; }

    }
}