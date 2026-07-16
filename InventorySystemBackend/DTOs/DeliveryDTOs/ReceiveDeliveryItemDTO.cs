namespace InventorySystemBackend.DTOs.DeliveryDTOs
{
    public class ReceiveDeliveryItemDTO
    {
        public int RequestItemId { get; set; }
        public int ReceivedQty { get; set; }
        public string? Remarks { get; set; }
    }
}
