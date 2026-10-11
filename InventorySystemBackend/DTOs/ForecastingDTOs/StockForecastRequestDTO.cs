namespace InventorySystemBackend.DTOs.ForecastingDTOs
{
    public class StockForecastRequestDTO
    {
        public int Year { get; set; }
        public int Month { get; set; }
        public int ProductId { get; set; }
        public int BranchId { get; set; }
    }
}
