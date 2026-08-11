namespace InventorySystemBackend.DTOs.DiscountDTOs
{
    public class AddDiscountDTO
    {
        public required string DiscountName { get; set; }
        public decimal DiscountPercent { get; set; } = 0;
        public decimal DiscountAmount { get; set; } = 0;
        public required string DiscountStatus { get; set; }
        public string? DiscountType { get; set; } = string.Empty;
        public required string DiscountPrefix { get; set; }
    }
}