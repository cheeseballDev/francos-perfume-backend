namespace InventorySystemBackend.DTOs.ForecastingDTOs
{
    public class ForecastResultDTO
    {
        public string Message { get; set; }
        public List<float> Forecast { get; set; } = new();
        public float ExpectedRevenue { get; set; }
        public float LowestRevenue { get; set; }
        public float HighestRevenue { get; set; }
    }
}
