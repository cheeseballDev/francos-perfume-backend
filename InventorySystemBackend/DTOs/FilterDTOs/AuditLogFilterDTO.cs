namespace InventorySystemBackend.DTOs.FilterDTOs
{
    public class AuditLogFilterDTO
    {
        public int PageCount { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? Search { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public List<string>? Module { get; set; }
    }
}