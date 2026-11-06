namespace InventorySystemBackend.DTOs.FilterDTOs
{
    public class RequestProductFilterDTO
    {
        public int ProductId { get; set; }
        public string ProductName { get; set; }
        public decimal ProductQty { get; set; }
    }
}
