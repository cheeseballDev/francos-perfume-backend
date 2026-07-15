using InventorySystemBackend.Models.Entities;

namespace InventorySystemBackend.DTOs.DeliveryDTOs
{
    public class ReceiveDeliveryDTO
    {
        public int ProductId { get; set; }
        public int QuantityReceived { get; set; }
        public DateTime ExpiryDate { get; set; }
        public List<RequestItems> Items { get; set; } = new();
    }
}