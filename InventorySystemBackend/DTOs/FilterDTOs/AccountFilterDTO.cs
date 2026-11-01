namespace InventorySystemBackend.DTOs.FilterDTOs
{
    public class AccountFilterDTO
    {
        public int PageCount { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string? Search { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public List<string>? AccountStatus { get; set; }
        public List<string>? EmployeeRole { get; set; }
        public List<string>? BranchLocation { get; set; }
        public string? EmployeeShift { get; set; }
    }
}