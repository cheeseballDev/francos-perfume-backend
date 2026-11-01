namespace InventorySystemBackend.DTOs.FilterDTOs
{
    public class DeliveryFilterDTO
    {
        public int PageCount { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? Search { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? FromBranch { get; set; }
        public string? ToBranch { get; set; }
        public List<string>? Status { get; set; }
        public string? Direction { get; set; }
    }
}