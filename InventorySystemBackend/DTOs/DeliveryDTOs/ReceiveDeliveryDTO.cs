using InventorySystemBackend.Models.Entities;

namespace InventorySystemBackend.DTOs.DeliveryDTOs
{
    public class ReceiveDeliveryDTO
    {
        public int product_id { get; set; }
        public int quantity_received { get; set; }
        public DateTime expiry_date { get; set; }
        public List<RequestItems> items { get; set; } = new();
    }
}
