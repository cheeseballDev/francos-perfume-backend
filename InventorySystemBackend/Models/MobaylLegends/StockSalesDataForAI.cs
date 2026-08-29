namespace InventorySystemBackend.Models.MobaylLegends
{
    public class StockSalesDataForAI
    {
        public DateTime Date { get; set; }
        public int Year { get; set; }
        public int Month { get; set; }
        public int Day { get; set; }
        public int DayOfWeek { get; set; }
        public int IsWeekend { get; set; }
        public int IsHoliday { get; set; }
        public int IsPayday { get; set; }
        public int HasDiscount { get; set; }
        public int IsPercentageDiscount { get; set; }
        public float DiscountPercent { get; set; }
        public float DiscountAmount { get; set; }
        public float UnitsSold { get; set; }
        public float Revenue { get; set; }
        public int Orders { get; set; }
        public float PreviousDayUnitsSold { get; set; }
        public float SameDayLastWeekUnitsSold { get; set; }
        public float SameDayLastMonthUnitsSold { get; set; }
        public float AverageUnitsSoldLast7Days { get; set; }
        public float AverageUnitsSoldLast30Days { get; set; }
        public float UnitsSoldGrowth7Days { get; set; }
        public float UnitsSoldGrowth30Days { get; set; }
        public float CurrentStock { get; set; }
    }
}
