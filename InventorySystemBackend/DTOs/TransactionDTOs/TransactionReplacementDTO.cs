namespace InventorySystemBackend.DTOs.TransactionDTOs
{
    public class TransactionReplacementDTO
    {
        public string ReplacementDisplayId { get; set; } = string.Empty;
        public string OriginalProductName { get; set; } = string.Empty;
        public string ReplacementProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal PriceDifference { get; set; }
        public string? UpgradeSalesOrderDisplayId { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string ReturnedItemAction { get; set; } = string.Empty;
        public DateTime ReplacedAt { get; set; }
    }
}
