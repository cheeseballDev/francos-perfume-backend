namespace InventorySystemBackend.DTOs.DeliveryDTOs
{
    public class DeliveryItemDTO
    {
        public int DeliveryItemId { get; set; }

        public int ProductId { get; set; }

        public string ProductName { get; set; }

        public int Quantity { get; set; }

        public string Status { get; set; }
    }
}