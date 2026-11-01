namespace InventorySystemBackend.DTOs.ForecastingDTOs
{
    public class ForecastInsightRequestDTO
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public int ProductId { get; set; }
        public int BranchId { get; set; }
        public bool Refresh { get; set; }
    }

    public class ForecastInsightResponseDTO
    {
        public ForecastInsightFactsDTO Facts { get; set; } = new();
        public ForecastInsightsDTO? Insights { get; set; }
        public string? InsightError { get; set; }
        public string Model { get; set; } = "";
        public DateTime GeneratedAt { get; set; }
        public bool Cached { get; set; }
    }

    public class ForecastInsightFactsDTO
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public int BranchId { get; set; }
        public string BranchName { get; set; } = "";
        public int ForecastYear { get; set; }
        public int ForecastMonth { get; set; }
        public string Today { get; set; } = "";
        public int CurrentStock { get; set; }
        public string StockStatus { get; set; } = "OK";
        public int LowStockThreshold { get; set; }
        public int PredictedUnitsForMonth { get; set; }
        public double PredictedDailyUnits { get; set; }
        public int RecommendedOrderQuantity { get; set; }
        public int UnitsSoldLast30Days { get; set; }
        public int UnitsSoldPrevious30Days { get; set; }
        public double? TrendPercent { get; set; }
        public double? DaysOfStockLeft { get; set; }
        public string? EstimatedStockoutDate { get; set; }
        public List<ForecastBranchStockDTO> OtherBranches { get; set; } = new();
        public List<ForecastBatchDTO> Batches { get; set; } = new();
        public List<ForecastCalendarEventDTO> CalendarEvents { get; set; } = new();
        public List<ForecastActionDTO> SuggestedActions { get; set; } = new();
        public List<ForecastExpiryRiskDTO> ExpiryRisks { get; set; } = new();
    }

    public class ForecastBranchStockDTO
    {
        public int BranchId { get; set; }
        public string BranchName { get; set; } = "";
        public bool IsWarehouse { get; set; }
        public int Quantity { get; set; }
        public int TransferableQuantity { get; set; }
    }

    public class ForecastBatchDTO
    {
        public int BatchId { get; set; }
        public string? BatchDisplayId { get; set; }
        public int Quantity { get; set; }
        public string? ExpiryDate { get; set; }
        public int? DaysToExpiry { get; set; }
    }

    public class ForecastCalendarEventDTO
    {
        public string Date { get; set; } = "";
        public string Type { get; set; } = "";
        public string Name { get; set; } = "";
    }

    public class ForecastActionDTO
    {
        public string Key { get; set; } = "";
        public string Type { get; set; } = "";
        public int Quantity { get; set; }
        public int? FromBranchId { get; set; }
        public string? FromBranchName { get; set; }
        public string? Message { get; set; }
    }

    public class ForecastExpiryRiskDTO
    {
        public string Key { get; set; } = "";
        public int BatchId { get; set; }
        public string? BatchDisplayId { get; set; }
        public string? ExpiryDate { get; set; }
        public int UnitsAtRisk { get; set; }
        public bool AlreadyExpired { get; set; }
        public string? Message { get; set; }
    }

    public class ForecastStockoutDTO
    {
        public bool AtRisk { get; set; }
        public string? EstimatedDate { get; set; }
        public double? DaysLeft { get; set; }
        public string? Message { get; set; }
    }

    public class ForecastInsightsDTO
    {
        public string Summary { get; set; } = "";
        public ForecastStockoutDTO Stockout { get; set; } = new();
        public List<ForecastActionDTO> Actions { get; set; } = new();
        public List<ForecastExpiryRiskDTO> ExpiryRisks { get; set; } = new();
        public List<string> OutsideFactors { get; set; } = new();
    }
}
