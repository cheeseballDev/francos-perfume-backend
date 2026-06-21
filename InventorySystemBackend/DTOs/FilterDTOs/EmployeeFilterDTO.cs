namespace InventorySystemBackend.DTOs.FilterDTOs
{
    public class EmployeeFilterDTO
    {
        public int page { get; set; } = 1;
        public int pageSize { get; set; } = 20;
        public string? search { get; set; }
        public DateTime? fromDate { get; set; }
        public DateTime? toDate { get; set; }
        public string? status { get; set; }
        public string? role { get; set; }
        public int? branch { get; set; }
    }
}
