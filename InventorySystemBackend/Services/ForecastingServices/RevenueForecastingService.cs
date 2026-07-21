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
                .OrderBy(x => x.SalesTimestamp)
                .ToListAsync();


            var trainingData = sales
                .GroupBy(x => new
                {
                    x.SalesTimestamp.Year,
                    x.SalesTimestamp.Month,
                    x.SalesTimestamp.Day
                })
                .Select(x =>
                {
                    var payment = x.SelectMany(y => y.Payments).FirstOrDefault();

                    return new SalesData
                    {
                        Month = x.Key.Month,
                        Day = x.Key.Day,
                        DayOfWeek = (float)new DateTime(x.Key.Year, x.Key.Month, x.Key.Day).DayOfWeek,
                        HasDiscount = payment?.DiscountName != null ? 1 : 0,
                        IsPercentageDiscount = payment?.DiscountType?.ToLower() == "percentage" ? 1 : 0,
                        DiscountPercent = float.TryParse(payment?.DiscountPercent, out var p) ? p : 0,
                        DiscountAmount = float.TryParse(payment?.DiscountAmount, out var a) ? a : 0,
                        IsHoliday = x.Key.Month == 12 ? 1 : 0,
                        TotalRevenue = (float)x.Sum(y => y.TotalAmount)
                    };
                })
                .ToList();

            var context = new MLContext();

            var pipeline = context.Transforms.Concatenate(
                    "Features",
                    nameof(SalesData.Month),
                    nameof(SalesData.Day),
                    nameof(SalesData.DayOfWeek),
                    nameof(SalesData.DiscountPercent),
                    nameof(SalesData.DiscountAmount),
                    nameof(SalesData.HasDiscount),
                    nameof(SalesData.IsPercentageDiscount),
                    nameof(SalesData.IsHoliday))
                .Append(context.Regression.Trainers.FastTree());

            var data = context.Data.LoadFromEnumerable(trainingData);
            var model = pipeline.Fit(data);
            var predictor = context.Model.CreatePredictionEngine<SalesData, SalesForecast>(model);
            float monthlyRevenue = 0;
            var daysInMonth = DateTime.DaysInMonth(dto.Year, dto.Month);

            for (int day = 1; day <= daysInMonth; day++)
            {
                var forecastDate = new DateTime(dto.Year, dto.Month, day);
                var prediction = predictor.Predict(new SalesData
                {
                    Month = dto.Month,
                    Day = day,
                    DayOfWeek = (float)forecastDate.DayOfWeek,
                    HasDiscount = dto.HasDiscount ? 1 : 0,
                    IsPercentageDiscount = dto.IsPercentageDiscount ? 1 : 0,
                    DiscountPercent = dto.DiscountPercent,
                    DiscountAmount = dto.DiscountAmount,
                    IsHoliday = dto.IsHoliday ? 1 : 0
                });
                monthlyRevenue += prediction.PredictedRevenue;
            }

            var monthName = new DateTime(dto.Year, dto.Month, 1).ToString("MMMM");
            return new ForecastResultDTO
            {
                Message = $"Forecasting result for {monthName}: {monthlyRevenue}",
                Forecast = new List<float>
                {
                    monthlyRevenue
                }
            };
        }
    }
}