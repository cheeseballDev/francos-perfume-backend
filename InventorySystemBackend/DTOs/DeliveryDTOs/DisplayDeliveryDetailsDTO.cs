namespace InventorySystemBackend.DTOs.DeliveryDTOs
{
    public class DisplayDeliveryDetailsDTO
    {
        public int DeliveryId { get; set; }

        public string DeliveryDisplayId { get; set; }

        public string DeliveryStatus { get; set; }

        public string Direction { get; set; }

        public string FromBranchName { get; set; }

        public string ToBranchName { get; set; }

        public DateTime CreatedAt { get; set; }

        public List<DeliveryItemDTO> Items { get; set; }
    }
}