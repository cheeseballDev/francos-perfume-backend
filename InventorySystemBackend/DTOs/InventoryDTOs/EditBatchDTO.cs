namespace InventorySystemBackend.DTOs.InventoryDTOs
{
    public class EditBatchDTO
    {
        public int product_id { get; set; }
        public int quantity { get; set; }
        public DateTime? expiry_date { get; set;  }

        // reason must be placed in logs
        public required string reason { get; set; }
    }
}