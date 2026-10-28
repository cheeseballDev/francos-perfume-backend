namespace InventorySystemBackend.DTOs.TransactionDTOs
{
    public class SalesReportDTO
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public string BranchName { get; set; } = string.Empty;
        public decimal TotalRevenue { get; set; }
        public List<ProductPerformanceDTO> Top10ByUnits { get; set; } = new();
        public List<ProductPerformanceDTO> Bottom10ByUnits { get; set; } = new();
        public List<ProductPerformanceDTO> Top10ByRevenue { get; set; } = new();
        public List<ProductPerformanceDTO> Bottom10ByRevenue { get; set; } = new();
    }
}
