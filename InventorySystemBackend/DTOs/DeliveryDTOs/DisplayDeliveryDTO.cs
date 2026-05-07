namespace InventorySystemBackend.DTOs.DeliveryDTOs
{
    public class DisplayDeliveryDTO
    {
        public string delivery_display_id { get; set; }
        public string product_name { get; set; }
        public string product_display_id { get; set; }
        public string branch_display_id { get; set; }
        public int quantity { get; set; }
        public string delivery_status { get; set; }
        public string delivered_by { get; set; }
        public string delivered_to { get; set; }
        public DateTime created_at { get; set; }
    }
}
