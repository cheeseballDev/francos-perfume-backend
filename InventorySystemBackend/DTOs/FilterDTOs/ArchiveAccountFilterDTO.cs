namespace InventorySystemBackend.DTOs.FilterDTOs
{
    public class ArchiveAccountFilterDTO
    {
        public int page { get; set; } = 1;
        public int pageSize { get; set; } = 20;
        public string? search { get; set; }
        public DateTime? fromDate { get; set; }
        public DateTime? toDate { get; set; }
        public string? branch { get; set; }
        public string? role { get; set; }
    }
}
