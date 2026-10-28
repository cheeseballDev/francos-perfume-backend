namespace InventorySystemBackend.DTOs.TransactionDTOs
{
    public class BranchTransactionQuery
    {
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public List<int> BranchIds { get; set; } = new();
    }
}
