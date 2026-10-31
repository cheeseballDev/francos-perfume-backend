namespace InventorySystemBackend.DTOs.FilterDTOs
{
    public class DiscountFilterDTO
    {
        public int PageCount { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? Search { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? DiscountStatus { get; set; }
        public string? DiscountType { get; set; }
    }
}