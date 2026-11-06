namespace InventorySystemBackend.DTOs.TransactionDTOs
{
    public class DisplayTransactionDTO
    {
        public int SalesOrderId { get; set; }
        public string SalesOrderDisplayId { get; set; } = string.Empty;
        public List<TransactionItemDTO> ProductList { get; set; } = new List<TransactionItemDTO>();
        public string ProcessedBy { get; set; } = string.Empty;
        public decimal Amount { get; set; }
        public DateTime TransactionDate { get; set; }
        public string? DiscountName { get; set; }
        public string? PaymentMethod { get; set; }
        public string? ReferenceNumber { get; set; }
        public string BranchLocation { get; set; } = string.Empty;
        public string TransactionType { get; set; } = "NOT REPLACED";
        public string? ReplacementsSalesOrderDisplayId { get; set; }
        public List<TransactionReplacementDTO> Replacements { get; set; } = new List<TransactionReplacementDTO>();
    }
}