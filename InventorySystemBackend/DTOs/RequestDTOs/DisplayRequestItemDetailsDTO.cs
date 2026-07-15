namespace InventorySystemBackend.DTOs.RequestDTOs
{
    public class DisplayRequestItemDetailsDTO
    {
        public int RequestItemId { get; set; }

        public string ProductDisplayId { get; set; }
        public string ProductName { get; set; }

        public int RequestedQty { get; set; }
        public int ReceivedQty { get; set; }

        public string ItemStatus { get; set; }
        public string? Remarks { get; set; }
    }
}