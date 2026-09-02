using Microsoft.AspNetCore.Mvc.ViewFeatures;

namespace InventorySystemBackend.DTOs.DeliveryDTOs
{
    public class DisplayDeliveryDTO
    {
        public int DeliveryId { get; set; }
        public int RequestId { get; set; }
        public string? DeliveryDisplayId { get; set; }
        public string? RequestDisplayId { get; set; }
        public string? Direction { get; set; }
        public string? DeliveryStatus { get; set; }
        public string? FromBranchName { get; set; }
        public string? ToBranchName { get; set; }
        public DateTime CreatedAt { get; set; }
        public int ItemCount { get; set; }
        public int TotalUnits { get; set; }
        public List<DeliveryItemDTO> Items { get; set; } = new List<DeliveryItemDTO>();
    }
}