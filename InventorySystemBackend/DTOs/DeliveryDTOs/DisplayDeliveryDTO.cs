namespace InventorySystemBackend.DTOs.DeliveryDTOs
{
    public class DisplayDeliveryDTO
    {
        public int delivery_id { get; set; }
        public string delivery_display_id { get; set; }
        public int quantity { get; set; }
        public string direction { get; set; }
        public string delivery_status { get; set; }
        public string from_branch_name { get; set; }
        public string to_branch_name { get; set; }
        public DateTime created_at { get; set; }
        public int item_count { get; set; }
    }
}
