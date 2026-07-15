namespace InventorySystemBackend.DTOs.POSDTOs
{
    public class POSItemDisplayDTO
    {
        public int ProductId { get; set; }
        public string? ProductName { get; set; }
        public string? ProductType { get; set; }
        public string? ProductGender { get; set; }
        public decimal ProductPrice { get; set; }
        public string? ProductImageUrl { get; set; }
        public int ProductQty { get; set; }
    }
}