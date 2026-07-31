using Microsoft.ML.Data;
public class SalesData
{
    public float Year { get; set; }
    public float Month { get; set; }
    public float Day { get; set; }
    public float MonthSin { get; set; }
    public float MonthCos { get; set; }
    public float DayOfWeek { get; set; }
    public float IsWeekend { get; set; }
    public float HasDiscount { get; set; }
    public float IsPercentageDiscount { get; set; }
    public float DiscountPercent { get; set; }
    public float DiscountAmount { get; set; }
    public float IsHoliday { get; set; }
    public float PreviousDayRevenue { get; set; }
    public float SameDayLastWeek { get; set; }
    public float SameDayLastMonth { get; set; }
    public float AverageRevenueLast7Days { get; set; }
    public float AverageRevenueLast30Days { get; set; }
    public float RevenueGrowth7Days { get; set; }
    public float RevenueGrowth30Days { get; set; }
    public float IsPayday { get; set; }

    [ColumnName("Label")]
    public float TotalRevenue { get; set; }
}