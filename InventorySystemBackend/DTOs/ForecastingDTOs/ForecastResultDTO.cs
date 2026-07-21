namespace InventorySystemBackend.DTOs.ForecastingDTOs
{
    public class ForecastResultDTO
    {
        public string Message { get; set; }
        public List<float> Forecast { get; set; } = new();
    }
}
