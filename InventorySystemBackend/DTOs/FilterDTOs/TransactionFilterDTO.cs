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
        public string? Branch { get; set; }
        public string? Product { get; set; }
        public string? Employee { get; set; }
        public string? Discount { get; set; }
        public string? PaymentMethod { get; set; }
    }
}
