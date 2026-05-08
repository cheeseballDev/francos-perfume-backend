namespace InventorySystemBackend.DTOs.RequestDTOs
{
    public class DisplayRequestItemDetailsDTO
    {
        public int request_item_id { get; set; }

        public string product_display_id { get; set; }
        public string product_name { get; set; }

        public int requested_qty { get; set; }
        public int received_qty { get; set; }

        public string item_status { get; set; }
        public string? remarks { get; set; }
    }
}
