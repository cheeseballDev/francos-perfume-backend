namespace InventorySystemBackend.DTOs.DeliveryDTOs
{
    public class DeliveryItemDTO
    {
        public int delivery_item_id { get; set; }

        public int product_id { get; set; }

        public string product_name { get; set; }

        public int quantity { get; set; }

        public string status { get; set; }
    }
}
