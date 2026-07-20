namespace InventorySystemBackend.DTOs.TransactionDTOs
{
    public class DisplayTransactionDTO
    {
        public string SalesOrderId { get; set; }
        public List<TransactionItemDTO> ProductList { get; set; }
        public string ProcessedBy { get; set; }
        public decimal Amount { get; set; }
        public DateTime TransactionDate { get; set; }
        public string? DiscountName { get; set; }
        public string PaymentMethod { get; set; }
    }
}