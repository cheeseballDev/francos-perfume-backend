using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.ForecastingDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Models.MobaylLegends;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using System.Globalization;

namespace InventorySystemBackend.Services.ForecastingServices
{
    public class StockForecastingService
    {
        private readonly DatabaseContext dbContext;

        public StockForecastingService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public bool IsHoliday(DateTime date)
        {
            var holidays = new List<DateTime>
            {
                new DateTime(date.Year, 1, 1),
                new DateTime(date.Year, 2, 14),
                new DateTime(date.Year, 2, 25),
                new DateTime(date.Year, 4, 9),
                new DateTime(date.Year, 5, 1),
                new DateTime(date.Year, 6, 12),
                new DateTime(date.Year, 8, 21),
                new DateTime(date.Year, 11, 1),
                new DateTime(date.Year, 11, 2),
                new DateTime(date.Year, 11, 30),
                new DateTime(date.Year, 12, 8),
                new DateTime(date.Year, 12, 24),
                new DateTime(date.Year, 12, 25),
                new DateTime(date.Year, 12, 30),
                new DateTime(date.Year, 12, 31)
            };

            return holidays.Contains(date.Date);
        }

        public async Task<ServiceResult> StockForecastAsync(StockForecastRequestDTO dto, ClaimsGetter claims)
        {
            if (dto.BranchId <= 1)
                return ServiceResult.Fail("This branch is not eligible for stock forecasting.");

            var targetDate = new DateTime(dto.Year, dto.Month, 1);
            var currentPhDate = DateTime.UtcNow.AddHours(8);
            var currentMonth = new DateTime(currentPhDate.Year, currentPhDate.Month, 1);

            if (targetDate < currentMonth)
            {
                return ServiceResult.Fail("Choose the current month or later.");
            }

            var sales = await dbContext.SalesOrderDetails
                .AsSplitQuery()
                .Include(x => x.Sales)
                    .ThenInclude(x => x.Payments)
                .Include(x => x.Products)
                .Where(x =>
                    x.Sales.BranchId == dto.BranchId &&
                    x.ProductId == dto.ProductId)
                .ToListAsync();

            var currentStock = await dbContext.InventoryBatchItems
                .Include(x => x.InventoryBatch)
                .Where(x =>
                    x.ProductId == dto.ProductId &&
                    x.InventoryBatch.BranchId == dto.BranchId)
                .SumAsync(x => x.Quantity);

            var groupedSales = sales
                .GroupBy(x => x.Sales.SalesTimestamp.AddHours(8).Date)
                .ToDictionary(g => g.Key, g => g.ToList());

            var dailyUnitsSold = new List<StockSalesData>();

            var maxDate = currentPhDate.Date.AddDays(-1);
            var minDate = groupedSales.Any() ? groupedSales.Keys.Min() : maxDate;

            if (minDate > maxDate)
            {
                minDate = maxDate;
            }

            for (var date = minDate; date <= maxDate; date = date.AddDays(1))
            {
                var exists = groupedSales.TryGetValue(date, out var dayDetails);
                var items = exists ? dayDetails! : new List<SalesOrderDetail>();
                var payments = items.SelectMany(x => x.Sales.Payments).ToList();

                float discountPercent = 0;
                float discountAmount = 0;

                if (payments.Any())
                {
                    var maxPercentPayment = payments.FirstOrDefault(p => !string.IsNullOrEmpty(p.DiscountPercent));
                    if (maxPercentPayment != null)
                    {
                        float.TryParse(maxPercentPayment.DiscountPercent, NumberStyles.Any, CultureInfo.InvariantCulture, out discountPercent);
                    }

                    var maxAmountPayment = payments.FirstOrDefault(p => !string.IsNullOrEmpty(p.DiscountAmount));
                    if (maxAmountPayment != null)
                    {
                        float.TryParse(maxAmountPayment.DiscountAmount, NumberStyles.Any, CultureInfo.InvariantCulture, out discountAmount);
                    }
                }

                bool isFebLastDay = date.Month == 2 && date.Day == DateTime.DaysInMonth(date.Year, 2);

                dailyUnitsSold.Add(new StockSalesData
                {
                    Year = date.Year,
                    MonthSin = (float)Math.Sin(2 * Math.PI * date.Month / 12),
                    MonthCos = (float)Math.Cos(2 * Math.PI * date.Month / 12),
                    Month = date.Month,
                    Day = date.Day,
                    DayOfWeek = (float)date.DayOfWeek,
                    IsWeekend = date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday ? 1 : 0,
                    HasDiscount = payments.Any(p => p.DiscountName != null) ? 1 : 0,
                    IsPercentageDiscount = payments.Any(p => p.DiscountType == "Percentage") ? 1 : 0,
                    DiscountPercent = discountPercent,
                    DiscountAmount = discountAmount,
                    IsHoliday = IsHoliday(date) ? 1 : 0,
                    IsPayday = date.Day == 15 || date.Day == 30 || isFebLastDay ? 1 : 0,
                    UnitsSold = items.Sum(x => x.Quantity),
                    CurrentStock = currentStock
                });
            }

            for (int i = 0; i < dailyUnitsSold.Count; i++)
            {
                dailyUnitsSold[i].PreviousDayUnitsSold = i >= 1 ? dailyUnitsSold[i - 1].UnitsSold : 0;
                dailyUnitsSold[i].SameDayLastWeekUnitsSold = i >= 7 ? dailyUnitsSold[i - 7].UnitsSold : 0;
                dailyUnitsSold[i].SameDayLastMonthUnitsSold = i >= 30 ? dailyUnitsSold[i - 30].UnitsSold : 0;

                dailyUnitsSold[i].AverageUnitsSoldLast7Days = i >= 7 ? dailyUnitsSold
                    .Skip(i - 7)
                    .Take(7)
                    .Average(x => x.UnitsSold) : 0;

                dailyUnitsSold[i].AverageUnitsSoldLast30Days = i >= 30 ? dailyUnitsSold
                    .Skip(i - 30)
                    .Take(30)
                    .Average(x => x.UnitsSold) : 0;

                if (i >= 14)
                {
                    var currentAvg = dailyUnitsSold.Skip(i - 7).Take(7).Average(x => x.UnitsSold);
                    var previousAvg = dailyUnitsSold.Skip(i - 14).Take(7).Average(x => x.UnitsSold);
                    dailyUnitsSold[i].UnitsSoldGrowth7Days = previousAvg == 0 ? 0 : (currentAvg - previousAvg) / previousAvg;
                }

                if (i >= 60)
                {
                    var currentAvg = dailyUnitsSold.Skip(i - 30).Take(30).Average(x => x.UnitsSold);
                    var previousAvg = dailyUnitsSold.Skip(i - 60).Take(30).Average(x => x.UnitsSold);
                    dailyUnitsSold[i].UnitsSoldGrowth30Days = previousAvg == 0 ? 0 : (currentAvg - previousAvg) / previousAvg;
                }
            }

            var monthlyDict = dailyUnitsSold
                .GroupBy(x => new { x.Year, x.Month })
                .ToDictionary(g => (g.Key.Year, g.Key.Month), g => new
                {
                    TotalUnits = (float)g.Sum(x => x.UnitsSold),
                    AvgDaily = (float)g.Average(x => x.UnitsSold),
                    MaxDaily = (float)g.Max(x => x.UnitsSold),
                    WeekendUnits = (float)g.Where(x => x.IsWeekend == 1).Sum(x => x.UnitsSold)
                });

            var trainingDailySales = dailyUnitsSold.TakeLast(180).ToList();

            var context = new MLContext();

            int trainingCount = (int)(trainingDailySales.Count * 0.8);
            if (trainingCount < 1) trainingCount = 1;

            var trainingData = trainingDailySales.Take(trainingCount).ToList();
            var testingData = trainingDailySales.Skip(trainingCount).ToList();
            if (!testingData.Any()) testingData = trainingData;

            var training = context.Data.LoadFromEnumerable(trainingData);
            var testing = context.Data.LoadFromEnumerable(testingData);

            var pipeline =
                context.Transforms.Concatenate(
                    "Features",
                    nameof(StockSalesData.Year),
                    nameof(StockSalesData.MonthSin),
                    nameof(StockSalesData.MonthCos),
                    nameof(StockSalesData.Day),
                    nameof(StockSalesData.DayOfWeek),
                    nameof(StockSalesData.IsWeekend),
                    nameof(StockSalesData.HasDiscount),
                    nameof(StockSalesData.IsPercentageDiscount),
                    nameof(StockSalesData.DiscountPercent),
                    nameof(StockSalesData.DiscountAmount),
                    nameof(StockSalesData.IsHoliday),
                    nameof(StockSalesData.IsPayday),
                    nameof(StockSalesData.PreviousDayUnitsSold),
                    nameof(StockSalesData.SameDayLastWeekUnitsSold),
                    nameof(StockSalesData.SameDayLastMonthUnitsSold),
                    nameof(StockSalesData.AverageUnitsSoldLast7Days),
                    nameof(StockSalesData.AverageUnitsSoldLast30Days),
                    nameof(StockSalesData.UnitsSoldGrowth7Days),
                    nameof(StockSalesData.UnitsSoldGrowth30Days),
                    nameof(StockSalesData.MonthTotalUnitsSold),
                    nameof(StockSalesData.MonthAverageDailyUnits),
                    nameof(StockSalesData.MonthMaxDailyUnits),
                    nameof(StockSalesData.MonthWeekendUnitsSold),
                    nameof(StockSalesData.CurrentStock)
                )
                .Append(context.Regression.Trainers.FastTree(
                    numberOfLeaves: 20,
                    numberOfTrees: 200,
                    minimumExampleCountPerLeaf: 5
                ));

            var model = pipeline.Fit(training);

            var testPredictions = model.Transform(testing);
            var metrics = context.Regression.Evaluate(testPredictions);

            var rmse = metrics.RootMeanSquaredError;

            var predictor = context.Model.CreatePredictionEngine<StockSalesData, StockForecast>(model);

            float predictedMonthUnitsSold = 0;

            int days = DateTime.DaysInMonth(dto.Year, dto.Month);

            var forecastHistory = dailyUnitsSold
                .Select(x => x.UnitsSold)
                .ToList();

            if (!forecastHistory.Any())
            {
                forecastHistory.Add(0);
            }

            for (int day = 1; day <= days; day++)
            {
                var date = new DateTime(dto.Year, dto.Month, day);

                bool isFebLastDay = date.Month == 2 && date.Day == DateTime.DaysInMonth(date.Year, 2);

                var prediction = predictor.Predict(new StockSalesData
                {
                    Year = dto.Year,
                    Month = dto.Month,
                    MonthSin = (float)Math.Sin(2 * Math.PI * date.Month / 12),
                    MonthCos = (float)Math.Cos(2 * Math.PI * date.Month / 12),
                    Day = day,
                    DayOfWeek = (float)date.DayOfWeek,
                    IsWeekend = date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday ? 1 : 0,
                    HasDiscount = 0,
                    IsPercentageDiscount = 0,
                    DiscountPercent = 0,
                    DiscountAmount = 0,
                    IsHoliday = IsHoliday(date) ? 1 : 0,
                    IsPayday = date.Day == 15 || date.Day == 30 || isFebLastDay ? 1 : 0,
                    PreviousDayUnitsSold = forecastHistory.LastOrDefault(),
                    SameDayLastWeekUnitsSold = forecastHistory.Count >= 7 ? forecastHistory[^7] : 0,
                    SameDayLastMonthUnitsSold = forecastHistory.Count >= 30 ? forecastHistory[^30] : 0,
                    AverageUnitsSoldLast7Days = forecastHistory.TakeLast(7).Average(),
                    AverageUnitsSoldLast30Days = forecastHistory.TakeLast(30).Average(),
                    UnitsSoldGrowth7Days = forecastHistory.Count >= 15 ?
                        (forecastHistory.Skip(forecastHistory.Count - 15).Take(7).Average() == 0 ? 0 :
                            (forecastHistory.Skip(forecastHistory.Count - 8).Take(7).Average() -
                             forecastHistory.Skip(forecastHistory.Count - 15).Take(7).Average()) /
                            forecastHistory.Skip(forecastHistory.Count - 15).Take(7).Average())
                        : 0,
                    UnitsSoldGrowth30Days = forecastHistory.Count >= 61 ?
                        (forecastHistory.Skip(forecastHistory.Count - 61).Take(30).Average() == 0 ? 0 :
                            (forecastHistory.Skip(forecastHistory.Count - 31).Take(30).Average() -
                             forecastHistory.Skip(forecastHistory.Count - 61).Take(30).Average()) /
                            forecastHistory.Skip(forecastHistory.Count - 61).Take(30).Average())
                        : 0,
                    CurrentStock = currentStock
                });

                prediction.PredictedMonthUnitsSold = Math.Max(0, prediction.PredictedMonthUnitsSold);
                var adjustedPrediction = (prediction.PredictedMonthUnitsSold * 0.7f) + (forecastHistory.LastOrDefault() * 0.3f);
                predictedMonthUnitsSold += adjustedPrediction;
                forecastHistory.Add(adjustedPrediction);
            }

            var predictedUnitsSold = (float)Math.Ceiling(predictedMonthUnitsSold);
            var recommendedOrderQuantity = Math.Max(0, (float)Math.Ceiling(predictedUnitsSold - currentStock));
            var product = sales.FirstOrDefault()?.Products;

            return ServiceResult.Ok(new StockForeacastResultDTO
            {
                ProductId = dto.ProductId,
                ProductName = product?.ProductName ?? "Unknown Product",
                CurrentStock = currentStock,
                PredictedUnitsSold = predictedUnitsSold,
                RecommendedOrderQuantity = recommendedOrderQuantity
            });
        }
    }
}