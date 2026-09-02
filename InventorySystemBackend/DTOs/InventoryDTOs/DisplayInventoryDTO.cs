namespace InventorySystemBackend.DTOs.InventoryDTOs
{
    public class DisplayInventoryDTO
    {
        public int ProductId { get; set; }
        public string? ProductDisplayId { get; set; }
        public string? ProductName { get; set; }
        public string? ProductType { get; set; }
        public string? ProductGender { get; set; }
        public string? ProductBarcode { get; set; }
        public string? ProductStatus { get; set; }
        public decimal ProductPrice { get; set; }
        public string? ProductImageUrl { get; set; }
        public DateTime ProductDateCreated { get; set; }
        public int? BranchId { get; set; }
        public string? BranchDisplayId { get; set; }
        public string? BranchName { get; set; }
        public int ProductQuantity { get; set; }
        public int ProductBatchCount { get; set; }
        public string? StockWarning { get; set; }
        public List<DisplayBatchDTO> Batches { get; set; } = new List<DisplayBatchDTO>();
    }
}
