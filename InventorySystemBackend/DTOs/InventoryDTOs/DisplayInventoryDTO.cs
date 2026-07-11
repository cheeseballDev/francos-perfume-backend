namespace InventorySystemBackend.DTOs.InventoryDTOs
{
    public class DisplayInventoryDTO
    {
        public int product_id { get; set; }
        public string? product_display_id { get; set; }
        public string? product_name { get; set; }
        public string? product_type { get; set; }
        public string? product_gender { get; set; }
        public string? product_barcode { get; set; }
        public string? product_status { get; set; }
        public decimal product_price { get; set; }
        public string? product_image_url { get; set; }
        public DateTime product_date_created { get; set; }
        public int? branch_id { get; set; }
        public string? branch_display_id { get; set; }
        public string? branch_name { get; set; }
        public int product_qty { get; set; }
        public int product_batch_count { get; set; }

        public List<DisplayBatchDTO> Batches { get; set; } = new List<DisplayBatchDTO>();
    }
}
