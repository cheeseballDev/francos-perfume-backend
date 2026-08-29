using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.ForecastingDTOs;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using InventorySystemBackend.Models.MobaylLegends;

namespace InventorySystemBackend.Services.ForecastingServices
{
    public class AI_API_StockForecastingService
    {
        private readonly DatabaseContext dbContext;
        private readonly IHttpClientFactory httpClientFactory;

        public AI_API_StockForecastingService(DatabaseContext dbContext, IHttpClientFactory httpClientFactory)
        {
            this.dbContext = dbContext;
            this.httpClientFactory = httpClientFactory;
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

        public async Task<StockForeacastResultDTO> ForecastStockUsingAI(StockForecastRequestDTO dto, ClaimsGetter claims)
        {
            var userBranchId = Convert.ToInt32(claims.BranchId);

            var salesDetails = await dbContext.SalesOrderDetails
                .AsSplitQuery()
                .Include(x => x.Sales)
                    .ThenInclude(x => x.Payments)
                .Include(x => x.Products)
                .Where(x =>
                    x.Sales.BranchId == userBranchId &&
                    x.ProductId == dto.ProductId)
                .OrderBy(x => x.Sales.SalesTimestamp)
                .ToListAsync();

            var currentStock = await dbContext.InventoryBatchItems
                .Include(x => x.InventoryBatch)
                .Where(x =>
                    x.ProductId == dto.ProductId &&
                    x.InventoryBatch.BranchId == userBranchId)
                .SumAsync(x => x.Quantity);

            var productName = salesDetails
                .FirstOrDefault()?
                .Products?
                .ProductName ?? "Unknown Product";

            var dailySales = salesDetails
                .GroupBy(x => x.Sales.SalesTimestamp.Date)
                .Select(g =>
                {
                    var payments = g
                        .SelectMany(x => x.Sales.Payments)
                        .ToList();

                    float discountPercent = 0;
                    float discountAmount = 0;

                    var payment = payments.FirstOrDefault();

                    float.TryParse(
                        payment?.DiscountPercent,
                        out discountPercent);

                    float.TryParse(
                        payment?.DiscountAmount,
                        out discountAmount);

                    return new StockSalesDataForAI
                    {
                        Date = g.Key,
                        Year = g.Key.Year,
                        Month = g.Key.Month,
                        Day = g.Key.Day,

                        UnitsSold = g.Sum(x => x.Quantity),
                        Orders = g
                            .Select(x => x.SalesOrderId)
                            .Distinct()
                            .Count(),

                        Revenue = g.Sum(x =>
                            (float)x.Quantity * (float)x.UnitPrice),

                        DayOfWeek = (int)g.Key.DayOfWeek,

                        IsWeekend =
                            g.Key.DayOfWeek == DayOfWeek.Saturday ||
                            g.Key.DayOfWeek == DayOfWeek.Sunday
                                ? 1
                                : 0,

                        IsHoliday = IsHoliday(g.Key) ? 1 : 0,

                        IsPayday =
                            g.Key.Day == 15 ||
                            g.Key.Day == 30
                                ? 1
                                : 0,

                        HasDiscount = payments.Any(
                            p => p.DiscountName != null)
                                ? 1
                                : 0,

                        IsPercentageDiscount = payments.Any(
                            p => p.DiscountType == "Percentage")
                                ? 1
                                : 0,

                        DiscountPercent = discountPercent,
                        DiscountAmount = discountAmount,

                        CurrentStock = currentStock
                    };
                })
                .OrderBy(x => x.Date)
                .ToList();

            for (int i = 0; i < dailySales.Count; i++)
            {
                var current = dailySales[i];

                current.PreviousDayUnitsSold =
                    i >= 1
                        ? dailySales[i - 1].UnitsSold
                        : 0;

                current.SameDayLastWeekUnitsSold =
                    i >= 7
                        ? dailySales[i - 7].UnitsSold
                        : 0;

                current.SameDayLastMonthUnitsSold =
                    i >= 30
                        ? dailySales[i - 30].UnitsSold
                        : 0;

                current.AverageUnitsSoldLast7Days =
                    i >= 7
                        ? dailySales
                            .Skip(i - 7)
                            .Take(7)
                            .Average(x => x.UnitsSold)
                        : 0;


                current.AverageUnitsSoldLast30Days =
                    i >= 30
                        ? dailySales
                            .Skip(i - 30)
                            .Take(30)
                            .Average(x => x.UnitsSold)
                        : 0;

                if (i >= 14)
                {
                    var currentAverage = dailySales
                        .Skip(i - 7)
                        .Take(7)
                        .Average(x => x.UnitsSold);

                    var previousAverage = dailySales
                        .Skip(i - 14)
                        .Take(7)
                        .Average(x => x.UnitsSold);

                    current.UnitsSoldGrowth7Days =
                        previousAverage == 0
                            ? 0
                            : (currentAverage - previousAverage)
                                / previousAverage;
                }
                else
                {
                    current.UnitsSoldGrowth7Days = 0;
                }

                if (i >= 60)
                {
                    var currentAverage = dailySales
                        .Skip(i - 30)
                        .Take(30)
                        .Average(x => x.UnitsSold);

                    var previousAverage = dailySales
                        .Skip(i - 60)
                        .Take(30)
                        .Average(x => x.UnitsSold);

                    current.UnitsSoldGrowth30Days =
                        previousAverage == 0
                            ? 0
                            : (currentAverage - previousAverage)
                                / previousAverage;
                }
                else
                {
                    current.UnitsSoldGrowth30Days = 0;
                }
            }


            var monthlySales = dailySales
                .GroupBy(x => new
                {
                    x.Year,
                    x.Month
                })
                .Select(g => new
                {
                    Year = g.Key.Year,
                    Month = g.Key.Month,

                    UnitsSold = g.Sum(x => x.UnitsSold),

                    Revenue = g.Sum(x => x.Revenue),

                    Orders = g.Sum(x => x.Orders),

                    AverageDailyUnitsSold =
                        g.Average(x => x.UnitsSold),

                    MaxDailyUnitsSold =
                        g.Max(x => x.UnitsSold),

                    MinDailyUnitsSold =
                        g.Min(x => x.UnitsSold),

                    WeekendUnitsSold =
                        g.Where(x => x.IsWeekend == 1)
                            .Sum(x => x.UnitsSold),

                    HolidayUnitsSold =
                        g.Where(x => x.IsHoliday == 1)
                            .Sum(x => x.UnitsSold),

                    PaydayUnitsSold =
                        g.Where(x => x.IsPayday == 1)
                            .Sum(x => x.UnitsSold),

                    DiscountDays =
                        g.Count(x => x.HasDiscount == 1),

                    PercentageDiscountDays =
                        g.Count(x => x.IsPercentageDiscount == 1)
                })
                .OrderBy(x => x.Year)
                .ThenBy(x => x.Month)
                .ToList();

            var last7Days = dailySales
                .TakeLast(7)
                .ToList();

            var last30Days = dailySales
                .TakeLast(30)
                .ToList();

            var recentSummary = new
            {
                Last7DaysUnitsSold =
                    last7Days.Sum(x => x.UnitsSold),

                Last30DaysUnitsSold =
                    last30Days.Sum(x => x.UnitsSold),

                AverageLast7Days =
                    last7Days.Any()
                        ? last7Days.Average(x => x.UnitsSold)
                        : 0,

                AverageLast30Days =
                    last30Days.Any()
                        ? last30Days.Average(x => x.UnitsSold)
                        : 0,

                CurrentStock = currentStock
            };

            var forecastingData = new
            {
                Product = new
                {
                    ProductId = dto.ProductId,
                    ProductName = productName,
                    CurrentStock = currentStock
                },

                ForecastTarget = new
                {
                    Year = dto.Year,
                    Month = dto.Month,
                    DaysInMonth = DateTime.DaysInMonth(dto.Year, dto.Month)
                },

                RecentSummary = recentSummary,

                DailySales = dailySales,

                MonthlySales = monthlySales
            };

            var salesJson = JsonSerializer.Serialize(
                forecastingData,
                new JsonSerializerOptions
                {
                    WriteIndented = false
                });


            var prompt = $@"
                You are an inventory forecasting system.

                Your task is to forecast the total number of units that will be sold
                for the requested product during the target month.

                Product:
                - Product ID: {dto.ProductId}
                - Product Name: {productName}
                - Current Stock: {currentStock}

                Forecast Target:
                - Year: {dto.Year}
                - Month: {dto.Month}
                - Days in Month: {DateTime.DaysInMonth(dto.Year, dto.Month)}

                The historical dataset below contains daily and monthly sales information.

                Use the following factors when making the forecast:

                1. Historical units sold
                2. Recent 7-day sales trend
                3. Recent 30-day sales trend
                4. Previous-day sales
                5. Same-day-last-week sales
                6. Same-day-last-month sales
                7. Weekly and monthly growth
                8. Day-of-week behavior
                9. Weekend behavior
                10. Holidays
                11. Payday behavior
                12. Discounts
                13. Revenue
                14. Order volume
                15. Current inventory level
                16. Historical monthly patterns

                Do not simply use the current stock as the predicted sales.

                The predictedUnitsSold should represent the expected total units sold
                during the ENTIRE target month.

                The recommendedOrderQuantity should represent how many additional
                units should be ordered so that the business can reasonably cover
                the predicted demand.

                Use:

                recommendedOrderQuantity =
                max(0, predictedUnitsSold - currentStock)

                Round predictedUnitsSold and recommendedOrderQuantity to reasonable
                whole-number inventory quantities.

                Historical forecasting data:

                {salesJson}

                Return ONLY valid JSON using exactly this structure:

                {{
                    ""productId"": {dto.ProductId},
                    ""productName"": ""{productName}"",
                    ""currentStock"": {currentStock},
                    ""predictedUnitsSold"": 0,
                    ""recommendedOrderQuantity"": 0
                }}

                Do not include explanations.
                Do not include markdown.
                Do not include additional fields.
                ";

            var requestBody = new
            {
                contents = new[]
                {
                    new
                    {
                        role = "user",
                        parts = new[]
                        {
                            new
                            {
                                text = prompt
                            }
                        }
                    }
                },

                generationConfig = new
                {
                    temperature = 0.2,
                    responseMimeType = "application/json"
                }
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var httpClient = httpClientFactory.CreateClient("GeminiService");
            var response = await httpClient.PostAsync($"models/gemini-3.6-flash:generateContent",content);
            var responseJson = await response.Content.ReadAsStringAsync();
            response.EnsureSuccessStatusCode();

            var geminiResponse = JsonSerializer.Deserialize<GeminiResponseDTO>(responseJson);

            var forecastJson =
                geminiResponse?
                    .Candidates?
                    .FirstOrDefault()?
                    .Content?
                    .Parts?
                    .FirstOrDefault()?
                    .Text;

            if (string.IsNullOrWhiteSpace(forecastJson))
            {
                throw new InvalidOperationException("DeepSeek returned an empty forecasting response.");
            }

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            var result = JsonSerializer.Deserialize<StockForeacastResultDTO>(forecastJson!, new JsonSerializerOptions
                    {
                        PropertyNameCaseInsensitive = true
                    });

            if (result == null)
            {
                throw new InvalidOperationException("DeepSeek forecast could not be deserialized.");
            }
            return result;
        }
    }

    public class GeminiResponseDTO
    {
        [JsonPropertyName("candidates")]
        public List<GeminiCandidateDTO>? Candidates { get; set; }
    }

    public class GeminiCandidateDTO
    {
        [JsonPropertyName("content")]
        public GeminiContentDTO? Content { get; set; }
    }

    public class GeminiContentDTO
    {
        [JsonPropertyName("parts")]
        public List<GeminiPartDTO>? Parts { get; set; }
    }

    public class GeminiPartDTO
    {
        [JsonPropertyName("text")]
        public string? Text { get; set; }
    }
}