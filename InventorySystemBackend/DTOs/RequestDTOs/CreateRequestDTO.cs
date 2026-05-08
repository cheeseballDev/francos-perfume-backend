using InventorySystemBackend.DTOs.POSDTOs;
using InventorySystemBackend.Models.Entities;

namespace InventorySystemBackend.DTOs.RequestDTOs
{
    public class CreateRequestDTO
    {
        public int product_id { get; set; }
        public int batch_id { get; set; }
        public int request_qty { get; set; }

        public string? request_message { get; set; }
        public int from_branch { get; set; }
        public int to_branch { get; set; }
        public string? delivery_type { get; set; }
        public List<RequestItems> items { get; set; } = new();

    }
}
