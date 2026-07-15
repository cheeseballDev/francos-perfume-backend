namespace InventorySystemBackend.DTOs.InventoryDTOs
{
    public class DisplayBatchDTO
    {
        public int BatchItemId { get; set; }
        public int BatchId { get; set; }
        public string? BatchDisplayId { get; set; }
        public string? BranchName { get; set; }
        public int Quantity { get; set; }
        public DateTime DateReceived { get; set; }
        public DateTime? TargetDate { get; set; }
    }
}
