namespace InventorySystemBackend.DTOs.InventoryDTOs
{
    public class DisplayBatchDTO
    {
        public int batch_item_id { get; set; }
        public int batch_id { get; set; }
        public string? batch_display_id { get; set; }
        public string? branch_name { get; set; }
        public int quantity { get; set; }
        public DateTime date_received { get; set; }
        public DateTime? target_date { get; set; }
    }
}
