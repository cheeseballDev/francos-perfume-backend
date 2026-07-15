namespace InventorySystemBackend.DTOs.POSDTOs
{
    public class ReceiptDTO
    {
        public string ReceiptNumber { get; set; } = string.Empty;
        public DateTime TransactionDate { get; set; }

        public string PaymentMethod { get; set; } = string.Empty;

        public List<ReceiptItemDTO> Items { get; set; } = new();

        public decimal Subtotal { get; set; }
        public decimal DiscountAmount { get; set; }
        public decimal VatableSales { get; set; }
        public decimal VatAmount { get; set; }
        public decimal Total { get; set; }

        public decimal AmountPaid { get; set; }
        public decimal Change { get; set; }
        public string Branch { get; set; } = string.Empty;
        public string TransactionId { get; set; } = string.Empty;
        public string EmployeeId { get; set; } = string.Empty;
        public string EmployeeName { get; set; } = string.Empty;
    }
}