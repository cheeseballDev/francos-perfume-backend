namespace InventorySystemBackend.DTOs.FilterDTOs
{
    public class TransactionFilterDTO
    {
        public int PageCount { get; set; } = 1;
        public int PageSize { get; set; } = 20;
        public string? Search { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int? ProcessedBy { get; set; }
        public string? Branches { get; set; }
        public string? Products { get; set; }
        public List<string>? Employees { get; set; }
        public string? Discounts { get; set; }
        public string? PaymentMethods { get; set; }
        public string? TransactionTypes { get; set; }
    }
}
