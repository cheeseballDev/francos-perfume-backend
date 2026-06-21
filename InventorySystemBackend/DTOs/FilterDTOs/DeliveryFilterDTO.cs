namespace InventorySystemBackend.DTOs.FilterDTOs
{
    public class DeliveryFilterDTO
    {
        public int page { get; set; } = 1;
        public int pageSize { get; set; } = 20;
        public string? search { get; set; }
        public DateTime? fromDate { get; set; }
        public DateTime? toDate { get; set; }
        public string? fromBranch { get; set; }
        public string? toBranch { get; set; }
        public string? status { get; set; }
        public string? direction { get; set; }
    }
}
