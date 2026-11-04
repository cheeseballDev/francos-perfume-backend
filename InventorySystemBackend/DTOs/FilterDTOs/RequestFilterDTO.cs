namespace InventorySystemBackend.DTOs.FilterDTOs
{
    public class RequestFilterDTO
    {
        public int PageCount { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? Search { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? RequestStatus { get; set; }
        public string? Direction { get; set; }
        public List<string>? Status { get; set; }
        public string FromBranch { get; set; } = string.Empty;
        public string ToBranch { get; set; } = string.Empty;
        public List<string>? Stage { get; set; }
    }
}