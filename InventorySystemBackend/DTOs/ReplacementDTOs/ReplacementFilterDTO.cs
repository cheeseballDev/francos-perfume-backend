namespace InventorySystemBackend.DTOs.ReplacementDTOs
{
    public class ReplacementFilterDTO
    {
        public int PageCount { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? Search { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? Reasons { get; set; }
        public string? ReturnedItemActions { get; set; }
        public string? Branches { get; set; }
    }
}
