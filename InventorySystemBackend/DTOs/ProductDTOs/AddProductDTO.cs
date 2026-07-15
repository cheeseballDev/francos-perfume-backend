namespace InventorySystemBackend.DTOs.ProductDTOs
{
    public class AddProductDTO
    {
        public required string ProductName { get; set; }
        public required string ProductType { get; set; }

        public string? ProductNote { get; set; }
        public string? ProductGender { get; set; }

        public DateTime ProductDateCreated { get; set; } = DateTime.UtcNow;
        public required string ProductBarcode { get; set; }
        public string? ProductDescription { get; set; }
        public decimal ProductPrice { get; set; } = 0.0m;
        public string ProductImageUrl { get; set; } = string.Empty;
    }
}