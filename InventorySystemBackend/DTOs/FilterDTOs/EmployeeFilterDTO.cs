namespace InventorySystemBackend.DTOs.FilterDTOs
{
    public class EmployeeFilterDTO
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? Search { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public string? Status { get; set; }
        public string? Role { get; set; }
        public int? Branch { get; set; }
    }
}