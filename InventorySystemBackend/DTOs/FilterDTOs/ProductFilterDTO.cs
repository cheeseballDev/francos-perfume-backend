namespace InventorySystemBackend.DTOs.FilterDTOs
{
    public class ProductFilterDTO
    {
        public int page { get; set; } = 1;
        public int pageSize { get; set; } = 20;
        public string? search { get; set; }
        //dates for inventory and product endpoints only
        public DateTime? fromDate { get; set; } = DateTime.UtcNow;
        public DateTime? toDate { get; set; } = DateTime.UtcNow;
        public string? product_type { get; set; }
        public string? product_gender { get; set; }
        //for inventory endpoint only
        public int? branch { get; set; }
    }
}
