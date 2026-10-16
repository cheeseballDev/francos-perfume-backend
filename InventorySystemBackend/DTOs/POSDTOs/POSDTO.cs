namespace InventorySystemBackend.DTOs.POSDTOs
{
    public class POSDTO
    {
        public string PaymentMethod { get; set; } = string.Empty;
        public string? ReferenceNumber { get; set; }
        public decimal AmountPaid { get; set; }
        public int DiscountId { get; set; } = 0;
        public List<SalesOrderItemDTO> Items { get; set; } = new();
    }
}