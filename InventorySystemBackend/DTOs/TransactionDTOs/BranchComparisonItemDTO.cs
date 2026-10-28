namespace InventorySystemBackend.DTOs.TransactionDTOs
{
    public class BranchComparisonItemDTO
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public decimal TotalRevenue { get; set; }
        public int TotalUnitsSold { get; set; }
        public int TotalTransactions { get; set; }
    }
}
