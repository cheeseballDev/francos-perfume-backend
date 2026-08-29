namespace InventorySystemBackend.DTOs.RequestDTOs
{
    public class RequestSummaryDTO
    {
        public int RequestId { get; set; }
        public int ProductCount { get; set; }
        public int TotalUnits { get; set; }
    }
}
