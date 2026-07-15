namespace InventorySystemBackend.DTOs.ProductDTOs
{
    public class DisplayProductDTO
    {
        public int ProductId { get; set; }
        public string? ProductDisplayId { get; set; }
        public string? ProductName { get; set; }
        public string? ProductType { get; set; }

        public string? ProductNote { get; set; }
        public string? ProductGender { get; set; }

        public DateTime ProductDateCreated { get; set; }
        public string? ProductBarcode { get; set; }
        public string? ProductDescription { get; set; }
        public decimal ProductPrice { get; set; }
        public string? ProductImageUrl { get; set; }
        public int TotalStock { get; set; }
    }
}
