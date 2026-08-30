namespace InventorySystemBackend.DTOs.RequestDTOs
{
    public class ApproveRejectRequestDTO
    {
        public string? Remarks {  get; set; }
        public int ProductId { get; set; }
        public bool IsApproved { get; set; }
        public int? RequestedItemQty { get; set; }
    }
}
