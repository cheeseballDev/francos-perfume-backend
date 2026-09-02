namespace InventorySystemBackend.DTOs.RequestDTOs
{
    public class ApproveRequestDTO
    {
        public string? Remarks {  get; set; }
        public int ProductId { get; set; }
        public int RequestedItemId { get; set; }
        public bool IsApproved { get; set; }
        public int? RequestedItemQty { get; set; }
    }
}
