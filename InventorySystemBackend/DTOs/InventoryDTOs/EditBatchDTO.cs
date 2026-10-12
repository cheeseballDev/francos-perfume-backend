namespace InventorySystemBackend.DTOs.InventoryDTOs
{
    public class EditBatchDTO
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public DateTime? ExpiryDate { get; set;  }

        // reason must be placed in logs
        public required string Reason { get; set; }
    }
}