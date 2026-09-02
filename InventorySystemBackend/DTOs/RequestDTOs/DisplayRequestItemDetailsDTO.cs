namespace InventorySystemBackend.DTOs.RequestDTOs
{
    public class DisplayRequestItemDetailsDTO
    {
        public int RequestItemId { get; set; }
        public int ProductId { get; set; }

        public string ProductDisplayId { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;

        public int RequestedQty { get; set; }
        public int ReceivedQty { get; set; }

        public string ItemStatus { get; set; } = string.Empty;
        public string? Remarks { get; set; }
    }
}