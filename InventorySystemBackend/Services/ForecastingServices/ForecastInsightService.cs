using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.ForecastingDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.ForecastingServices
{
    public class ForecastInsightService
    {
        private const int LowStockThreshold = 20;
        private const int ExpiryLookaheadDays = 120;
        private const string DefaultModel = "claude-haiku-5-5";
        private static readonly TimeSpan PhOffset = TimeSpan.FromHours(8);

        private static readonly JsonSerializerOptions JsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private const string InsightSystemPrompt = """
            You are an inventory analyst for Franco's Perfume, a perfume retailer in the Philippines.
            You receive a JSON object of facts about one product at one branch. Every number in it was calculated by the system.
            Write short, practical insights for a store manager.

            Rules:
            - Use only the numbers in the facts. Never invent, round differently or change a number.
            - Do not recommend quantities other than those in suggestedActions.
            - Plain English, no markdown, each message under 30 words.
            - If there is nothing worth saying for a section, use an empty string, empty object or empty list.
            - expiryRisks are units that may not sell before their sell-by date deadline. The perfume is still in good condition; the date is a target for selling it, not a sign that it went bad.
            - For every expiryRisks item, suggest selling those units at a discount or in a promo or bundle so they move before the date. If alreadyExpired is true, suggest a clearance discount.
            - Never suggest disposing of, throwing away, discarding or destroying any units, and never say the perfume is spoiled or bad.

            Reply with JSON only, in exactly this shape:
            {
              "summary": "one or two sentences on expected demand and the stock situation",
              "stockoutMessage": "when stock is expected to run out and why it matters, or empty",
              "actionMessages": { "<key from suggestedActions>": "why this action makes sense" },
              "expiryMessages": { "<key from expiryRisks>": "a discount or promo suggestion to sell these units before their sell-by date" },
              "outsideFactors": ["holidays, paydays or gift seasons in calendarEvents that may affect demand"]
            }
            """;

        private readonly DatabaseContext dbContext;
        private readonly StockForecastingService stockForecastingService;
        private readonly IHttpClientFactory httpClientFactory;
        private readonly IConfiguration configuration;

        public ForecastInsightService(
            DatabaseContext dbContext,
            StockForecastingService stockForecastingService,
            IHttpClientFactory httpClientFactory,
            IConfiguration configuration)
        {
            this.dbContext = dbContext;
            this.stockForecastingService = stockForecastingService;
            this.httpClientFactory = httpClientFactory;
            this.configuration = configuration;
        }

        private string InsightModel => configuration["ClaudeSettings:InsightsModel"] ?? DefaultModel;

        private static DateTime TodayPh => (DateTime.UtcNow + PhOffset).Date;

        public async Task<ServiceResult> GetInsightsAsync(ForecastInsightRequestDTO dto, ClaimsGetter claims)
        {
            var accessError = CheckBranchAccess(dto.BranchId, claims);
            if (accessError != null) return accessError;

            var today = DateOnly.FromDateTime(TodayPh);

            if (!dto.Refresh)
            {
                var cached = await FindCachedAsync(dto.ProductId, dto.BranchId, dto.Year, dto.Month, today);
                if (cached != null) return ServiceResult.Ok(cached);
            }

            var factsResult = await BuildFactsAsync(dto.ProductId, dto.BranchId, dto.Year, dto.Month, claims);
            if (!factsResult.Success) return factsResult;
            var facts = (ForecastInsightFactsDTO)factsResult.Data!;

            var response = new ForecastInsightResponseDTO
            {
                Facts = facts,
                Model = InsightModel,
                GeneratedAt = DateTime.UtcNow,
                Cached = false
            };

            var factsJson = JsonSerializer.Serialize(facts, JsonOptions);
            var (text, error) = await CallClaudeAsync(InsightSystemPrompt, factsJson, 2000);

            var output = text != null ? ParseInsightOutput(text) : null;

            if (output != null)
            {
                response.Insights = MergeInsights(facts, output);
                await SaveCacheAsync(dto, today, response);
            }
            else
            {
                response.InsightError = error ?? "The AI returned an answer that could not be read.";
            }

            return ServiceResult.Ok(response);
        }

        private ServiceResult? CheckBranchAccess(int branchId, ClaimsGetter claims)
        {
            if (string.Equals(claims.Role, "OWNER", StringComparison.OrdinalIgnoreCase)) return null;
            if (int.TryParse(claims.BranchId, out var ownBranch) && ownBranch == branchId) return null;
            return ServiceResult.Fail("You can only view insights for your own branch.");
        }

        private async Task<ForecastInsightResponseDTO?> FindCachedAsync(int productId, int branchId, int year, int month, DateOnly today)
        {
            var row = await dbContext.ForecastInsights
                .AsNoTracking()
                .Where(x => x.ProductId == productId && x.BranchId == branchId &&
                            x.ForecastYear == year && x.ForecastMonth == month &&
                            x.InsightDate == today)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync();

            if (row == null) return null;

            try
            {
                var cached = JsonSerializer.Deserialize<ForecastInsightResponseDTO>(row.Payload, JsonOptions);
                if (cached == null) return null;
                cached.Cached = true;
                return cached;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private async Task SaveCacheAsync(ForecastInsightRequestDTO dto, DateOnly today, ForecastInsightResponseDTO response)
        {
            var stale = await dbContext.ForecastInsights
                .Where(x => x.ProductId == dto.ProductId && x.BranchId == dto.BranchId &&
                            x.ForecastYear == dto.Year && x.ForecastMonth == dto.Month)
                .ToListAsync();
            dbContext.ForecastInsights.RemoveRange(stale);

            dbContext.ForecastInsights.Add(new ForecastInsight
            {
                ProductId = dto.ProductId,
                BranchId = dto.BranchId,
                ForecastYear = dto.Year,
                ForecastMonth = dto.Month,
                InsightDate = today,
                Model = response.Model,
                Payload = JsonSerializer.Serialize(response, JsonOptions),
                CreatedAt = DateTime.UtcNow
            });

            await dbContext.SaveChangesAsync();
        }

        private async Task<ServiceResult> BuildFactsAsync(int productId, int branchId, int year, int month, ClaimsGetter claims)
        {
            var forecastResult = await stockForecastingService.StockForecastAsync(new StockForecastRequestDTO
            {
                Year = year,
                Month = month,
                ProductId = productId,
                BranchId = branchId
            }, claims);

            if (!forecastResult.Success) return forecastResult;
            if (forecastResult.Data is not StockForeacastResultDTO forecast)
                return ServiceResult.Fail("The forecast returned no data.");

            var product = await dbContext.Products.AsNoTracking().FirstOrDefaultAsync(p => p.ProductId == productId);
            var branches = await dbContext.Branches.AsNoTracking().ToListAsync();
            var branch = branches.FirstOrDefault(b => b.BranchId == branchId);

            var today = TodayPh;
            var daysInMonth = DateTime.DaysInMonth(year, month);

            var currentStock = (int)Math.Round(forecast.CurrentStock);
            var predictedUnits = (int)Math.Round(forecast.PredictedUnitsSold);
            var recommended = (int)Math.Round(forecast.RecommendedOrderQuantity);
            var dailyRate = daysInMonth > 0 ? predictedUnits / (double)daysInMonth : 0;

            var todayStartUtc = DateTime.SpecifyKind(today - PhOffset, DateTimeKind.Utc);
            var last30StartUtc = todayStartUtc.AddDays(-30);
            var previous30StartUtc = todayStartUtc.AddDays(-60);

            var recentSales = await dbContext.SalesOrderDetails
                .AsNoTracking()
                .Where(d => d.ProductId == productId &&
                            d.Sales.BranchId == branchId &&
                            d.Sales.SalesTimestamp >= previous30StartUtc &&
                            d.Sales.SalesTimestamp < todayStartUtc)
                .Select(d => new { d.Quantity, d.Sales.SalesTimestamp })
                .ToListAsync();

            var last30 = recentSales.Where(s => s.SalesTimestamp >= last30StartUtc).Sum(s => s.Quantity);
            var previous30 = recentSales.Where(s => s.SalesTimestamp < last30StartUtc).Sum(s => s.Quantity);
            double? trend = previous30 > 0 ? Math.Round((last30 - previous30) * 100.0 / previous30, 1) : null;

            double? daysLeft = dailyRate > 0 ? Math.Round(currentStock / dailyRate, 1) : null;
            string? stockoutDate = daysLeft.HasValue ? today.AddDays(Math.Floor(daysLeft.Value)).ToString("yyyy-MM-dd") : null;

            var stockByBranch = await dbContext.InventoryBatchItems
                .AsNoTracking()
                .Where(b => b.ProductId == productId && b.InventoryBatch != null && b.InventoryBatch.BranchId != branchId)
                .GroupBy(b => b.InventoryBatch!.BranchId)
                .Select(g => new { BranchId = g.Key, Quantity = g.Sum(b => b.Quantity) })
                .ToListAsync();

            var otherBranches = stockByBranch
                .Select(s =>
                {
                    var info = branches.FirstOrDefault(b => b.BranchId == s.BranchId);
                    var isWarehouse = info?.IsWarehouse ?? false;
                    return new ForecastBranchStockDTO
                    {
                        BranchId = s.BranchId,
                        BranchName = info?.BranchLocation ?? $"Branch {s.BranchId}",
                        IsWarehouse = isWarehouse,
                        Quantity = s.Quantity,
                        TransferableQuantity = isWarehouse ? s.Quantity : Math.Max(0, s.Quantity - LowStockThreshold)
                    };
                })
                .Where(b => b.Quantity > 0)
                .OrderByDescending(b => b.IsWarehouse)
                .ThenByDescending(b => b.TransferableQuantity)
                .Take(5)
                .ToList();

            var batchRows = await dbContext.InventoryBatchItems
                .AsNoTracking()
                .Where(b => b.ProductId == productId && b.Quantity > 0 &&
                            b.InventoryBatch != null && b.InventoryBatch.BranchId == branchId)
                .Select(b => new
                {
                    b.BatchId,
                    b.InventoryBatch!.BatchDisplayId,
                    b.InventoryBatch.ExpiryDate,
                    b.Quantity
                })
                .ToListAsync();

            var batches = batchRows
                .OrderBy(b => b.ExpiryDate ?? DateTime.MaxValue)
                .Select(b =>
                {
                    DateTime? expiryPh = b.ExpiryDate.HasValue ? (ToUtc(b.ExpiryDate.Value) + PhOffset).Date : null;
                    return new ForecastBatchDTO
                    {
                        BatchId = b.BatchId,
                        BatchDisplayId = b.BatchDisplayId,
                        Quantity = b.Quantity,
                        ExpiryDate = expiryPh?.ToString("yyyy-MM-dd"),
                        DaysToExpiry = expiryPh.HasValue ? (int)(expiryPh.Value - today).TotalDays : null
                    };
                })
                .ToList();

            var facts = new ForecastInsightFactsDTO
            {
                ProductId = productId,
                ProductName = product?.ProductName ?? forecast.ProductName,
                BranchId = branchId,
                BranchName = branch?.BranchLocation ?? $"Branch {branchId}",
                ForecastYear = year,
                ForecastMonth = month,
                Today = today.ToString("yyyy-MM-dd"),
                CurrentStock = currentStock,
                StockStatus = currentStock <= 0 ? "OUT_OF_STOCK" : currentStock <= LowStockThreshold ? "LOW" : "OK",
                LowStockThreshold = LowStockThreshold,
                PredictedUnitsForMonth = predictedUnits,
                PredictedDailyUnits = Math.Round(dailyRate, 2),
                RecommendedOrderQuantity = recommended,
                UnitsSoldLast30Days = last30,
                UnitsSoldPrevious30Days = previous30,
                TrendPercent = trend,
                DaysOfStockLeft = daysLeft,
                EstimatedStockoutDate = stockoutDate,
                OtherBranches = otherBranches,
                Batches = batches.Take(8).ToList(),
                CalendarEvents = BuildCalendarEvents(year, month),
                SuggestedActions = BuildActions(recommended, otherBranches, branches, branchId),
                ExpiryRisks = BuildExpiryRisks(batches, dailyRate)
            };

            return ServiceResult.Ok(facts);
        }

        private static DateTime ToUtc(DateTime value) =>
            value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : DateTime.SpecifyKind(value, DateTimeKind.Utc);

        private static List<ForecastActionDTO> BuildActions(
            int recommended,
            List<ForecastBranchStockDTO> otherBranches,
            List<Branches> allBranches,
            int targetBranchId)
        {
            var actions = new List<ForecastActionDTO>();
            if (recommended <= 0) return actions;

            var warehouse = allBranches.FirstOrDefault(b => b.IsWarehouse && b.BranchId != targetBranchId);
            if (warehouse != null)
            {
                actions.Add(new ForecastActionDTO
                {
                    Key = $"transfer-{warehouse.BranchId}",
                    Type = "TRANSFER",
                    Quantity = recommended,
                    FromBranchId = warehouse.BranchId,
                    FromBranchName = warehouse.BranchLocation
                });
            }

            var store = otherBranches
                .Where(b => !b.IsWarehouse && b.TransferableQuantity > 0)
                .OrderByDescending(b => b.TransferableQuantity)
                .FirstOrDefault();

            if (store != null)
            {
                actions.Add(new ForecastActionDTO
                {
                    Key = $"transfer-{store.BranchId}",
                    Type = "TRANSFER",
                    Quantity = Math.Min(recommended, store.TransferableQuantity),
                    FromBranchId = store.BranchId,
                    FromBranchName = store.BranchName
                });
            }

            if (actions.Count == 0)
            {
                actions.Add(new ForecastActionDTO { Key = "reorder", Type = "REORDER", Quantity = recommended });
            }

            return actions;
        }

        private static List<ForecastExpiryRiskDTO> BuildExpiryRisks(List<ForecastBatchDTO> batches, double dailyRate)
        {
            var risks = new List<ForecastExpiryRiskDTO>();
            double unitsAhead = 0;

            foreach (var batch in batches.Where(b => b.DaysToExpiry.HasValue))
            {
                var days = batch.DaysToExpiry!.Value;
                int unitsAtRisk;

                if (days < 0)
                {
                    unitsAtRisk = batch.Quantity;
                }
                else
                {
                    var expectedSoldByExpiry = dailyRate * days;
                    var demandLeftForBatch = Math.Max(0, expectedSoldByExpiry - unitsAhead);
                    unitsAtRisk = Math.Max(0, batch.Quantity - (int)Math.Floor(demandLeftForBatch));
                }

                unitsAhead += batch.Quantity;

                if (unitsAtRisk > 0 && days <= ExpiryLookaheadDays)
                {
                    risks.Add(new ForecastExpiryRiskDTO
                    {
                        Key = $"batch-{batch.BatchId}",
                        BatchId = batch.BatchId,
                        BatchDisplayId = batch.BatchDisplayId,
                        ExpiryDate = batch.ExpiryDate,
                        UnitsAtRisk = unitsAtRisk,
                        AlreadyExpired = days < 0
                    });
                }
            }

            return risks.Take(5).ToList();
        }

        private static List<ForecastCalendarEventDTO> BuildCalendarEvents(int year, int month)
        {
            var events = new List<ForecastCalendarEventDTO>();
            var holidays = new Dictionary<(int Month, int Day), string>
            {
                [(1, 1)] = "New Year's Day",
                [(2, 14)] = "Valentine's Day",
                [(2, 25)] = "EDSA People Power Anniversary",
                [(4, 9)] = "Araw ng Kagitingan",
                [(5, 1)] = "Labor Day",
                [(6, 12)] = "Independence Day",
                [(8, 21)] = "Ninoy Aquino Day",
                [(11, 1)] = "All Saints' Day",
                [(11, 2)] = "All Souls' Day",
                [(11, 30)] = "Bonifacio Day",
                [(12, 8)] = "Feast of the Immaculate Conception",
                [(12, 24)] = "Christmas Eve",
                [(12, 25)] = "Christmas Day",
                [(12, 30)] = "Rizal Day",
                [(12, 31)] = "New Year's Eve"
            };

            var daysInMonth = DateTime.DaysInMonth(year, month);
            for (var day = 1; day <= daysInMonth; day++)
            {
                var date = new DateTime(year, month, day);
                var iso = date.ToString("yyyy-MM-dd");

                if (holidays.TryGetValue((month, day), out var holiday))
                    events.Add(new ForecastCalendarEventDTO { Date = iso, Type = "HOLIDAY", Name = holiday });

                if (day == 15 || day == 30 || (month == 2 && day == daysInMonth))
                    events.Add(new ForecastCalendarEventDTO { Date = iso, Type = "PAYDAY", Name = "Payday" });
            }

            if (month == 2)
                events.Add(new ForecastCalendarEventDTO { Date = $"{year}-02-14", Type = "GIFT_SEASON", Name = "Valentine's Day" });
            if (month == 5)
                events.Add(new ForecastCalendarEventDTO { Date = NthSunday(year, 5, 2).ToString("yyyy-MM-dd"), Type = "GIFT_SEASON", Name = "Mother's Day" });
            if (month == 6)
                events.Add(new ForecastCalendarEventDTO { Date = NthSunday(year, 6, 3).ToString("yyyy-MM-dd"), Type = "GIFT_SEASON", Name = "Father's Day" });
            if (month == 12)
                events.Add(new ForecastCalendarEventDTO { Date = $"{year}-12-01", Type = "GIFT_SEASON", Name = "Christmas shopping season" });

            return events.OrderBy(e => e.Date).ToList();
        }

        private static DateTime NthSunday(int year, int month, int n)
        {
            var first = new DateTime(year, month, 1);
            var offset = ((int)DayOfWeek.Sunday - (int)first.DayOfWeek + 7) % 7;
            return first.AddDays(offset + (n - 1) * 7);
        }

        private static ForecastInsightsDTO MergeInsights(ForecastInsightFactsDTO facts, ClaudeInsightOutput output)
        {
            var actions = facts.SuggestedActions.Select(a => new ForecastActionDTO
            {
                Key = a.Key,
                Type = a.Type,
                Quantity = a.Quantity,
                FromBranchId = a.FromBranchId,
                FromBranchName = a.FromBranchName,
                Message = output.ActionMessages != null && output.ActionMessages.TryGetValue(a.Key, out var m) && !string.IsNullOrWhiteSpace(m)
                    ? m.Trim()
                    : null
            }).ToList();

            var expiry = facts.ExpiryRisks.Select(r => new ForecastExpiryRiskDTO
            {
                Key = r.Key,
                BatchId = r.BatchId,
                BatchDisplayId = r.BatchDisplayId,
                ExpiryDate = r.ExpiryDate,
                UnitsAtRisk = r.UnitsAtRisk,
                AlreadyExpired = r.AlreadyExpired,
                Message = output.ExpiryMessages != null && output.ExpiryMessages.TryGetValue(r.Key, out var m) && !string.IsNullOrWhiteSpace(m)
                    ? m.Trim()
                    : null
            }).ToList();

            var forecastMonthEnd = new DateTime(facts.ForecastYear, facts.ForecastMonth, DateTime.DaysInMonth(facts.ForecastYear, facts.ForecastMonth));
            var atRisk = facts.StockStatus != "OK" ||
                (facts.EstimatedStockoutDate != null &&
                 DateTime.ParseExact(facts.EstimatedStockoutDate, "yyyy-MM-dd", CultureInfo.InvariantCulture) <= forecastMonthEnd);

            return new ForecastInsightsDTO
            {
                Summary = (output.Summary ?? "").Trim(),
                Stockout = new ForecastStockoutDTO
                {
                    AtRisk = atRisk,
                    EstimatedDate = facts.EstimatedStockoutDate,
                    DaysLeft = facts.DaysOfStockLeft,
                    Message = string.IsNullOrWhiteSpace(output.StockoutMessage) ? null : output.StockoutMessage.Trim()
                },
                Actions = actions,
                ExpiryRisks = expiry,
                OutsideFactors = (output.OutsideFactors ?? new List<string>())
                    .Where(f => !string.IsNullOrWhiteSpace(f))
                    .Select(f => f.Trim())
                    .Take(4)
                    .ToList()
            };
        }

        private static ClaudeInsightOutput? ParseInsightOutput(string text)
        {
            var start = text.IndexOf('{');
            var end = text.LastIndexOf('}');
            if (start < 0 || end <= start) return null;

            try
            {
                return JsonSerializer.Deserialize<ClaudeInsightOutput>(text.Substring(start, end - start + 1), JsonOptions);
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private async Task<(string? Text, string? Error)> CallClaudeAsync(string system, string userContent, int maxTokens)
        {
            var body = new
            {
                model = InsightModel,
                max_tokens = maxTokens,
                output_config = new { effort = "low" },
                system,
                messages = new[] { new { role = "user", content = userContent } }
            };

            try
            {
                var client = httpClientFactory.CreateClient("ClaudeService");
                using var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
                using var response = await client.PostAsync("v1/messages", content);
                var raw = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                    return (null, $"The AI service returned an error ({(int)response.StatusCode}): {ReadApiError(raw)}");

                using var doc = JsonDocument.Parse(raw);
                if (!doc.RootElement.TryGetProperty("content", out var blocks)) return (null, "The AI returned an empty answer.");

                if (doc.RootElement.TryGetProperty("stop_reason", out var stopReason) && stopReason.GetString() == "max_tokens")
                    return (null, "The AI answer was cut off. Try again.");

                var text = new StringBuilder();
                foreach (var block in blocks.EnumerateArray())
                {
                    if (block.TryGetProperty("type", out var type) && type.GetString() == "text" &&
                        block.TryGetProperty("text", out var value))
                    {
                        text.Append(value.GetString());
                    }
                }

                return text.Length > 0 ? (text.ToString(), null) : (null, "The AI returned an empty answer.");
            }
            catch (TaskCanceledException)
            {
                return (null, "The AI took too long to respond.");
            }
            catch (HttpRequestException)
            {
                return (null, "Could not reach the AI service.");
            }
        }

        private static string ReadApiError(string raw)
        {
            try
            {
                using var doc = JsonDocument.Parse(raw);
                if (doc.RootElement.TryGetProperty("error", out var error) &&
                    error.TryGetProperty("message", out var message))
                {
                    return message.GetString() ?? "Unknown error.";
                }
            }
            catch (JsonException)
            {
            }

            return raw.Length > 200 ? raw[..200] : raw;
        }

                private class ClaudeInsightOutput
        {
            public string? Summary { get; set; }
            public string? StockoutMessage { get; set; }
            public Dictionary<string, string>? ActionMessages { get; set; }
            public Dictionary<string, string>? ExpiryMessages { get; set; }
            public List<string>? OutsideFactors { get; set; }
        }
    }
}
