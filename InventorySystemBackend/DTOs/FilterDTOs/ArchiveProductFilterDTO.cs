namespace InventorySystemBackend.DTOs.FilterDTOs
{
    public class ArchiveProductFilterDTO
    {
        public int page { get; set; } = 1;
        public int pageSize { get; set; } = 20;
        public string? search { get; set; }
        public DateTime? fromDate { get; set; }
        public DateTime? toDate { get; set; }
        public string? product_type { get; set; }
        public string? product_gender { get; set; }
    }
}
