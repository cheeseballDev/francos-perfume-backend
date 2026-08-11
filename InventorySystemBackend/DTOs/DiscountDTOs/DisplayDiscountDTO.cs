namespace InventorySystemBackend.DTOs.DiscountDTOs
{
    public class DisplayDiscountDTO
    {
        public int DiscountId { get; set; }
        public required string DiscountName { get; set; }
        public string DiscountType { get; set; }
        public decimal DiscountPercent { get; set; } = 0;
        public decimal DiscountAmount { get; set; } = 0;
        public required string DiscountStatus { get; set; }
        public required string DiscountPrefix { get; set; }
        public DateTime DiscountCreated { get; set; }
    }
}