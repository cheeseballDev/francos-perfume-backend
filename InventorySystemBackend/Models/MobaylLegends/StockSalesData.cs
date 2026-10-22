using Microsoft.ML.Data;

public class StockSalesData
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
    public float IsPayday { get; set; }
    public float PreviousDayUnitsSold { get; set; }
    public float SameDayLastWeekUnitsSold { get; set; }
    public float SameDayLastMonthUnitsSold { get; set; }
    public float AverageUnitsSoldLast7Days { get; set; }
    public float AverageUnitsSoldLast30Days { get; set; }
    public float UnitsSoldGrowth7Days { get; set; }
    public float UnitsSoldGrowth30Days { get; set; }
    public float CurrentStock { get; set; }
    public float MonthTotalUnitsSold { get; set; }
    public float MonthAverageDailyUnits { get; set; }
    public float MonthMaxDailyUnits { get; set; }
    public float MonthWeekendUnitsSold { get; set; }
    [ColumnName("Label")]
    public float UnitsSold { get; set; }
}