namespace InventorySystemBackend.DTOs.RequestDTOs
{
    public class CreateRequestItemDTO
    {
        public int product_id { get; set; }
        public int requested_qty { get; set; }
    }
}
