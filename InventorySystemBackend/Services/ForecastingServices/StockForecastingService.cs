using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.ForecastingDTOs;
using InventorySystemBackend.Models.MobaylLegends;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;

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
                new DateTime(date.Year, 2, 25),
                new DateTime(date.Year, 4, 9),
                new DateTime(date.Year, 5, 1),
                new DateTime(date.Year, 6, 12),
                new DateTime(date.Year, 8, 21),
                new DateTime(date.Year, 11, 1),
                new DateTime(date.Year, 11, 2),
                new DateTime(date.Year, 11, 30),
                new DateTime(date.Year, 12, 25),
                new DateTime(date.Year, 12, 30),
                new DateTime(date.Year, 12, 31)
            };

            return holidays.Contains(date.Date);
        }


        public async Task<StockForeacastResultDTO> StockForecastAsync(StockForecastRequestDTO dto, ClaimsGetter claims)
        {
            var userBranchId = Convert.ToInt32(claims.BranchId);

            var sales = await dbContext.SalesOrderDetails
                .AsSplitQuery()
                .Include(x => x.Sales)
                    .ThenInclude(x => x.Payments)
                .Include(x => x.Products)
                .Where(x =>
                    x.Sales.BranchId == userBranchId &&
                    x.ProductId == dto.ProductId)
                .ToListAsync();

            var currentStock = await dbContext.InventoryBatchItems
                .Include(x => x.InventoryBatch)
                .Where(x =>
                    x.ProductId == dto.ProductId &&
                    x.InventoryBatch.BranchId == userBranchId)
                .SumAsync(x => x.Quantity);

            var dailyUnitsSold = sales
                .GroupBy(x => x.Sales.SalesTimestamp.Date)
                .Select(g =>
                {
                    var payments = g
                        .SelectMany(x => x.Sales.Payments)
                        .ToList();

                    var payment = payments.FirstOrDefault();

                    float discountPercent = 0;
                    float discountAmount = 0;

                    float.TryParse(payment?.DiscountPercent, out discountPercent);
                    float.TryParse(payment?.DiscountAmount, out discountAmount);



                    return new StockSalesData
                    {
                        Year = g.Key.Year,
                        MonthSin = (float)Math.Sin(2 * Math.PI * g.Key.Month / 12),
                        MonthCos = (float)Math.Cos(2 * Math.PI * g.Key.Month / 12),
                        Month = g.Key.Month,
                        Day = g.Key.Day,

                        DayOfWeek = (float)g.Key.DayOfWeek,

                        IsWeekend =
                            g.Key.DayOfWeek == DayOfWeek.Saturday ||
                            g.Key.DayOfWeek == DayOfWeek.Sunday ? 1 : 0,

                        HasDiscount = payments.Any(p => p.DiscountName != null) ? 1 : 0,

                        IsPercentageDiscount = payments.Any(p => p.DiscountType == "Percentage") ? 1 : 0,
                        DiscountPercent = discountPercent,
                        DiscountAmount = discountAmount,

                        IsHoliday = IsHoliday(g.Key) ? 1 : 0,
                        IsPayday =
                            g.Key.Day == 15 ||
                            g.Key.Day == 30
                            ? 1 : 0,


                        UnitsSold = g.Sum(x => x.Quantity),
                        CurrentStock = currentStock
                    };
                })
                .OrderBy(x => x.Year)
                .ThenBy(x => x.Month)
                .ThenBy(x => x.Day)
                .ToList();

            var context = new MLContext();

            int trainingCount = (int)(dailyUnitsSold.Count * 0.8);

            var trainingData = dailyUnitsSold
                .Take(trainingCount)
                .ToList();

            var testingData = dailyUnitsSold
                .Skip(trainingCount)
                .ToList();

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
                    var currentAvg = dailyUnitsSold
                        .Skip(i - 7)
                        .Take(7)
                        .Average(x => x.UnitsSold);

                    var previousAvg = dailyUnitsSold
                        .Skip(i - 14)
                        .Take(7)
                        .Average(x => x.UnitsSold);

                    dailyUnitsSold[i].UnitsSoldGrowth7Days = previousAvg == 0 ? 0 : (currentAvg - previousAvg) / previousAvg;
                }
                else
                {
                    dailyUnitsSold[i].UnitsSoldGrowth7Days = 0;
                }

                if (i >= 60)
                {
                    var currentAvg = dailyUnitsSold
                        .Skip(i - 30)
                        .Take(30)
                        .Average(x => x.UnitsSold);

                    var previousAvg = dailyUnitsSold
                        .Skip(i - 60)
                        .Take(30)
                        .Average(x => x.UnitsSold);

                    dailyUnitsSold[i].UnitsSoldGrowth30Days = previousAvg == 0 ? 0 : (currentAvg - previousAvg) / previousAvg;
                }
                else
                {
                    dailyUnitsSold[i].UnitsSoldGrowth30Days = 0;
                }
            }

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

            for (int day = 1; day <= days; day++)
            {
                var date = new DateTime(dto.Year, dto.Month, day);

                var prediction = predictor.Predict(new StockSalesData
                {
                    Year = dto.Year,
                    Month = dto.Month,
                    MonthSin = (float)Math.Sin(2 * Math.PI * date.Month / 12),
                    MonthCos = (float)Math.Cos(2 * Math.PI * date.Month / 12),
                    Day = day,

                    DayOfWeek = (float)date.DayOfWeek,

                    IsWeekend =
                        date.DayOfWeek == DayOfWeek.Saturday ||
                        date.DayOfWeek == DayOfWeek.Sunday ? 1 : 0,

                    HasDiscount = 0,
                    IsPercentageDiscount = 0,
                    DiscountPercent = 0,
                    DiscountAmount = 0,

                    IsHoliday = IsHoliday(date) ? 1 : 0,

                    IsPayday =
                            date.Day == 15 ||
                            date.Day == 30
                            ? 1 : 0,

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

            var predictionError = rmse * days;
            var predictedUnitsSold = predictedMonthUnitsSold;
            var recommendedOrderQuantity = Math.Max(0, (float)Math.Ceiling(predictedUnitsSold - currentStock));
            var product = sales.FirstOrDefault()?.Products;

            return new StockForeacastResultDTO
            {
                ProductId = dto.ProductId,
                ProductName = product?.ProductName ?? "Unknown Product",
                CurrentStock = currentStock,
                PredictedUnitsSold = predictedUnitsSold,
                RecommendedOrderQuantity = recommendedOrderQuantity
            };
        }
    }
}