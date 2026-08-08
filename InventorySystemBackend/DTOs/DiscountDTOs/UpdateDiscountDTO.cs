namespace InventorySystemBackend.DTOs.DiscountDTOs
{
    public class UpdateDiscountDTO
    {
        public string DiscountName { get; set; }
        public decimal DiscountPercent { get; set; } = 0;
        public decimal DiscountAmount { get; set; } = 0;
        public string DiscountStatus { get; set; }
        public string DiscountType { get; set; }
        public string DiscountPrefix { get; set; }
    }
}
