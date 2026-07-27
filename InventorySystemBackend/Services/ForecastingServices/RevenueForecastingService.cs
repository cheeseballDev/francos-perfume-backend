using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.ForecastingDTOs;
using InventorySystemBackend.Models.MobaylLegends;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;

namespace InventorySystemBackend.Services.ForecastingServices
{
    public class RevenueForecastingService
    {
        private readonly DatabaseContext dbContext;

        public RevenueForecastingService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ForecastResultDTO> ForecastRevenueAsync(RevenueForecastRequestDTO dto)
        {
            var sales = await dbContext.SalesOrders
                .Include(x => x.Payments)
                .ToListAsync();

            var dailyRevenue = sales
                .GroupBy(x => x.SalesTimestamp.Date)
                .Select(g =>
                {
                    var payment = g
                        .SelectMany(x => x.Payments)
                        .FirstOrDefault();

                    float discountPercent = 0;
                    float discountAmount = 0;

                    float.TryParse(payment?.DiscountPercent, out discountPercent);
                    float.TryParse(payment?.DiscountAmount, out discountAmount);

                    return new SalesData
                    {
                        Year = g.Key.Year,
                        Month = g.Key.Month,
                        Day = g.Key.Day,
                        DayOfWeek = (float)g.Key.DayOfWeek,
                        IsWeekend =
                            g.Key.DayOfWeek == DayOfWeek.Saturday ||
                            g.Key.DayOfWeek == DayOfWeek.Sunday ? 1 : 0,

                        HasDiscount = payment?.DiscountName != null ? 1 : 0,
                        IsPercentageDiscount =
                            payment?.DiscountType == "Percentage" ? 1 : 0,

                        DiscountPercent = discountPercent,
                        DiscountAmount = discountAmount,

                        IsHoliday = g.Key.Month == 12 ? 1 : 0,

                        TotalRevenue = (float)g.Sum(x => x.TotalAmount)
                    };
                })
                .OrderBy(x => x.Year)
                .ThenBy(x => x.Month)
                .ThenBy(x => x.Day)
                .ToList();

            var context = new MLContext();

            var data = context.Data.LoadFromEnumerable(dailyRevenue);

            var pipeline =
                context.Transforms.Concatenate(
                    "Features",
                    nameof(SalesData.Year),
                    nameof(SalesData.Month),
                    nameof(SalesData.Day),
                    nameof(SalesData.DayOfWeek),
                    nameof(SalesData.IsWeekend),
                    nameof(SalesData.HasDiscount),
                    nameof(SalesData.IsPercentageDiscount),
                    nameof(SalesData.DiscountPercent),
                    nameof(SalesData.DiscountAmount),
                    nameof(SalesData.IsHoliday))
                .Append(context.Regression.Trainers.FastTree());

            var model = pipeline.Fit(data);

            var predictor =
                context.Model.CreatePredictionEngine<SalesData, SalesForecast>(model);

            float predictedMonthRevenue = 0;

            int days = DateTime.DaysInMonth(dto.Year, dto.Month);

            for (int day = 1; day <= days; day++)
            {
                var date = new DateTime(dto.Year, dto.Month, day);

                var prediction = predictor.Predict(new SalesData
                {
                    Year = dto.Year,
                    Month = dto.Month,
                    Day = day,
                    DayOfWeek = (float)date.DayOfWeek,
                    IsWeekend =
                        date.DayOfWeek == DayOfWeek.Saturday ||
                        date.DayOfWeek == DayOfWeek.Sunday ? 1 : 0,

                    HasDiscount = dto.HasDiscount ? 1 : 0,
                    IsPercentageDiscount =
                        dto.IsPercentageDiscount ? 1 : 0,

                    DiscountPercent = dto.DiscountPercent,
                    DiscountAmount = dto.DiscountAmount,

                    IsHoliday = dto.IsHoliday ? 1 : 0
                });

                predictedMonthRevenue += prediction.PredictedRevenue;
            }

            return new ForecastResultDTO
            {
                Forecast = new List<float>
                {
                    predictedMonthRevenue
                }
            };
        }
    }
}