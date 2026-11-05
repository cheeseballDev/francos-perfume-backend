namespace InventorySystemBackend.DTOs.ReplacementDTOs
{
    public class CreateReplacementDTO
    {
        public int SalesOrderDetailId { get; set; }
        public int ReplacementProductId { get; set; }
        public int Quantity { get; set; } = 1;
        public string Reason { get; set; } = string.Empty;
        public string ReturnedItemAction { get; set; } = string.Empty;
        public bool Inspected { get; set; }
        public string? Remarks { get; set; }
        public string? PaymentMethod { get; set; }
        public decimal AmountPaid { get; set; }
        public string? ReferenceNumber { get; set; }
    }
}
