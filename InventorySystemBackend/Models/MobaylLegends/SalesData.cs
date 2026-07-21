using Microsoft.ML.Data;

namespace InventorySystemBackend.Models.MobaylLegends
{
    public class SalesData
    {
        public float Month { get; set; }
        public float Day { get; set; }
        public float DayOfWeek { get; set; }
        public float PreviousMonthRevenue { get; set; }
        public float HasDiscount { get; set; }
        public float IsPercentageDiscount { get; set; }
        public float DiscountPercent { get; set; }
        public float DiscountAmount { get; set; }
        public float IsHoliday { get; set; }
        [ColumnName("Label")]
        public float TotalRevenue { get; set; }
    }
}
