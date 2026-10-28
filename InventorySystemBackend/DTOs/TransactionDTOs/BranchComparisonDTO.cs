namespace InventorySystemBackend.DTOs.TransactionDTOs
{
    public class BranchComparisonDTO
    {
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        public List<BranchComparisonItemDTO> BranchMetrics { get; set; } = new();
    }
}
