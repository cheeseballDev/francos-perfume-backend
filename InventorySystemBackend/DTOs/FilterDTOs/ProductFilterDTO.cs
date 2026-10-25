namespace InventorySystemBackend.DTOs.FilterDTOs
{
    public class ProductFilterDTO
    {
        public int PageCount { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? Search { get; set; }
        //dates for inventory and product endpoints only
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? ProductType { get; set; }
        public string? ProductGender { get; set; }
        //for inventory endpoint only
        public string? Branch { get; set; }
        public string? StockStatus { get; set; }
    }
}
