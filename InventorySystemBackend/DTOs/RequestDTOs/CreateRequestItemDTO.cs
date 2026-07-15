namespace InventorySystemBackend.DTOs.RequestDTOs
{
    public class CreateRequestItemDTO
    {
        public int ProductId { get; set; }
        public int RequestedQty { get; set; }
    }
}