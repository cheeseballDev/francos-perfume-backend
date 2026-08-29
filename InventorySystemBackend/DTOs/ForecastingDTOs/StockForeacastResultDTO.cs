namespace InventorySystemBackend.DTOs.ForecastingDTOs
{
    public class StockForeacastResultDTO
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; } = "";
        public float CurrentStock { get; set; }
        public float PredictedUnitsSold { get; set; }
        public float RecommendedOrderQuantity { get; set; }
    }
}
