namespace InventorySystemBackend.DTOs.TransactionDTOs
{
    public class TransactionItemDTO
    {
        public string ProductName { get; set; } = string.Empty;
        public int Qty { get; set; }
    }
}