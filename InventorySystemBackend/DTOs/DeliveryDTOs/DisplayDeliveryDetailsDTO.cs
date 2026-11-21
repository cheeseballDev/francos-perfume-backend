namespace InventorySystemBackend.DTOs.DeliveryDTOs
{
    public class DisplayDeliveryDetailsDTO
    {
        public int DeliveryId { get; set; }
        public string? Comment { get; set; }
        public string? RequestRemarks { get; set; }
        public string? RequestMessage { get; set; }

        public string DeliveryDisplayId { get; set; } = string.Empty;

        public string DeliveryStatus { get; set; } = string.Empty;

        public string Direction { get; set; } = string.Empty;

        public string FromBranchName { get; set; } = string.Empty;

        public string ToBranchName { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; }
        public string CreatedBy { get; set; } = string.Empty;

        public List<DeliveryItemDTO> Items { get; set; } = new List<DeliveryItemDTO>();
    }
}