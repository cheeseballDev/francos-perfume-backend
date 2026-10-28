namespace InventorySystemBackend.DTOs.TransactionDTOs
{
    public class ProductPerformanceDTO
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = string.Empty;
        public int TotalUnitsSold { get; set; }
        public decimal TotalRevenue { get; set; }
    }
}
