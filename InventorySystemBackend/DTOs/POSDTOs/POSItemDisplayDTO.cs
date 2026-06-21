namespace InventorySystemBackend.DTOs.POSDTOs
{
    public class POSItemDisplayDTO
    {
        public int product_id { get; set; }
        public string? product_name { get; set; }
        public string? product_type { get; set; }
        public string? product_gender { get; set; }
        public decimal product_price { get; set; }
        public string? product_image_url{ get; set; }
        public int product_qty { get; set; }
    }
}
