using InventorySystemBackend.Models.Entities;

namespace InventorySystemBackend.DTOs.DeliveryDTOs
{
    public class ReceiveDeliveryDTO
    {
        public DateTime? ExpiryDate { get; set; }
        public string? Comments { get; set; }

        public List<ReceiveDeliveryItemDTO> Items { get; set; } = new List<ReceiveDeliveryItemDTO>();
    }
}