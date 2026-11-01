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


        public async Task<ForecastResultDTO> ForecastRevenueAsync(RevenueForecastRequestDTO dto)
        {
            var sales = await dbContext.SalesOrders
                .Include(x => x.Payments)
                .Where(x => x.SalesTimestamp < FilipinoTime.StartOfDayUtc(new DateTime(dto.Year, dto.Month, 1)))
                .ToListAsync();

            var dailyRevenue = sales
                .GroupBy(x => FilipinoTime.ToPh(x.SalesTimestamp).Date)
                .Select(g =>
                {
                    var payments = g
                        .SelectMany(x => x.Payments)
                        .ToList();

                    var payment = payments.FirstOrDefault();

                    float discountPercent = 0;
                    float discountAmount = 0;

                    float.TryParse(payment?.DiscountPercent, out discountPercent);
                    float.TryParse(payment?.DiscountAmount, out discountAmount);



                    return new SalesData
                    {
                        Year = g.Key.Year,
                        MonthSin = (float)Math.Sin(2 * Math.PI * g.Key.Month / 12),
                        MonthCos =(float)Math.Cos(2 * Math.PI * g.Key.Month / 12),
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


                        TotalRevenue = (float)g.Sum(x => x.TotalAmount)
                    };
                })
                .OrderBy(x => x.Year)
                .ThenBy(x => x.Month)
                .ThenBy(x => x.Day)
                .ToList();
        
            var context = new MLContext();

            int trainingCount = (int)(dailyRevenue.Count * 0.8);

            var trainingData = dailyRevenue
                .Take(trainingCount)
                .ToList();

            var testingData = dailyRevenue
                .Skip(trainingCount)
                .ToList();

            for (int i = 0; i < dailyRevenue.Count; i++)
            {
                dailyRevenue[i].PreviousDayRevenue = i >= 1 ? dailyRevenue[i - 1].TotalRevenue : 0;
                dailyRevenue[i].SameDayLastWeek = i >= 7 ? dailyRevenue[i - 7].TotalRevenue : 0;
                dailyRevenue[i].SameDayLastMonth = i >= 30 ? dailyRevenue[i - 30].TotalRevenue : 0;

                dailyRevenue[i].AverageRevenueLast7Days = i >= 7 ? dailyRevenue
                    .Skip(i - 7)
                    .Take(7)
                    .Average(x => x.TotalRevenue) : 0;

                dailyRevenue[i].AverageRevenueLast30Days = i >= 30 ? dailyRevenue
                    .Skip(i - 30)
                    .Take(30)
                    .Average(x => x.TotalRevenue) : 0;

                dailyRevenue[i].RevenueGrowth7Days = i >= 14? (dailyRevenue
                    .Skip(i - 7)
                    .Take(7)
                    .Average(x => x.TotalRevenue)
                    -
                    dailyRevenue
                    .Skip(i - 14)
                    .Take(7)
                    .Average(x => x.TotalRevenue))
                    /
                    dailyRevenue
                    .Skip(i - 14)
                    .Take(7)
                    .Average(x => x.TotalRevenue): 0;

                dailyRevenue[i].RevenueGrowth30Days = i >= 60 ? (dailyRevenue
                    .Skip(i - 30)
                    .Take(30)
                    .Average(x => x.TotalRevenue)
                    -
                    dailyRevenue
                    .Skip(i - 60)
                    .Take(30)
                    .Average(x => x.TotalRevenue))
                    /
                    dailyRevenue
                    .Skip(i - 60)
                    .Take(30)
                    .Average(x => x.TotalRevenue) : 0;

            }

            var training = context.Data.LoadFromEnumerable(trainingData);

            var testing = context.Data.LoadFromEnumerable(testingData);

            var pipeline =
                context.Transforms.Concatenate(
                    "Features",
                    nameof(SalesData.Year),
                    nameof(SalesData.MonthSin),
                    nameof(SalesData.MonthCos),
                    nameof(SalesData.Day),
                    nameof(SalesData.DayOfWeek),
                    nameof(SalesData.IsWeekend),
                    nameof(SalesData.HasDiscount),
                    nameof(SalesData.IsPercentageDiscount),
                    nameof(SalesData.DiscountPercent),
                    nameof(SalesData.DiscountAmount),
                    nameof(SalesData.IsHoliday),
                    nameof(SalesData.IsPayday),
                    nameof(SalesData.PreviousDayRevenue),
                    nameof(SalesData.SameDayLastWeek),
                    nameof(SalesData.SameDayLastMonth),
                    nameof(SalesData.RevenueGrowth7Days),
                    nameof(SalesData.RevenueGrowth30Days),
                    nameof(SalesData.AverageRevenueLast7Days),
                    nameof(SalesData.AverageRevenueLast30Days)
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

            var predictor = context.Model.CreatePredictionEngine<SalesData, SalesForecast>(model);

            float predictedMonthRevenue = 0;

            int days = DateTime.DaysInMonth(dto.Year, dto.Month);

            var forecastHistory = dailyRevenue
                .Select(x => x.TotalRevenue)
                .ToList();

            for (int day = 1; day <= days; day++)
            {
                var date = new DateTime(dto.Year, dto.Month, day);

                var prediction = predictor.Predict(new SalesData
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

                    HasDiscount = dto.HasDiscount ? 1 : 0,

                    IsPercentageDiscount = dto.IsPercentageDiscount ? 1 : 0,
                    DiscountPercent = dto.DiscountPercent,
                    DiscountAmount = dto.DiscountAmount,

                    IsHoliday = IsHoliday(date) ? 1 : 0,

                    IsPayday =
                            date.Day == 15 ||
                            date.Day == 30
                            ? 1 : 0,

                    PreviousDayRevenue = forecastHistory.LastOrDefault(),
                    SameDayLastWeek = forecastHistory.Count >= 7 ? forecastHistory[^7] : 0,
                    SameDayLastMonth = forecastHistory.Count >= 30 ? forecastHistory[^30] : 0,
                    AverageRevenueLast7Days = forecastHistory.TakeLast(7).Average(),
                    AverageRevenueLast30Days = forecastHistory.TakeLast(30).Average()
                });
                var maxAllowedRevenue = forecastHistory.Count > 0 ?
                    forecastHistory
                        .TakeLast(30)
                        .Average()
                        * 3 : float.MaxValue;

                prediction.PredictedRevenue = Math.Max(0, prediction.PredictedRevenue);
                var adjustedPrediction = (prediction.PredictedRevenue * 0.7f) + (forecastHistory.LastOrDefault() * 0.3f);
                predictedMonthRevenue += adjustedPrediction;
                forecastHistory.Add(adjustedPrediction);
            }

            var monthlyError = rmse * days;

            return new ForecastResultDTO
            {
                Forecast = new List<float>
            {
                predictedMonthRevenue
            },
                ExpectedRevenue = predictedMonthRevenue,
                LowestRevenue = (float)Math.Max(0,predictedMonthRevenue - monthlyError),
                HighestRevenue = (float)(predictedMonthRevenue + monthlyError)
            };
        }
    }
}