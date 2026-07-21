namespace InventorySystemBackend.DTOs.ForecastingDTOs
{
    public class RevenueForecastRequestDTO
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public float DiscountPercent { get; set; }
        public float DiscountAmount { get; set; }
        public bool HasDiscount { get; set; }
        public bool IsPercentageDiscount { get; set; }
        public bool IsHoliday { get; set; }
    }
}
