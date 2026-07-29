namespace InventorySystemBackend.DTOs.TransactionDTOs
{
    public class TransactionImportDTO
    {
        public string ProcessedBy { get; set; }
        public string EmployeeDisplayId { get; set; }
        public string BranchLocation { get; set; }
        public decimal Amount { get; set; }
        public string PaymentMethod { get; set; }
        public string DiscountName { get; set; }
        public string ProductDisplayId { get; set; }
        public string ProductName { get; set; }
        public int Qty { get; set; }
        public DateTime TransactionDate { get; set; }
        public DateTime? ImportTimestamp { get; set; }
    }
}
