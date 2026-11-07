namespace InventorySystemBackend.DTOs.DeliveryDTOs
{
    public class DeliveryItemDTO
    {
        public int DeliveryItemId { get; set; }

        public int ProductId { get; set; }
        public string ProductDisplayId { get; set; } = string.Empty;

        public string ProductName { get; set; } = string.Empty;

        public int Quantity { get; set; }

        public string Status { get; set; } = string.Empty;
        public int RequestItemId { get; set; }
        public int ReceivedQty { get; set; }
    }
}