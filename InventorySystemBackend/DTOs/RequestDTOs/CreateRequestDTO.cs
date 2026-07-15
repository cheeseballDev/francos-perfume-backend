using InventorySystemBackend.DTOs.POSDTOs;
using InventorySystemBackend.Models.Entities;

namespace InventorySystemBackend.DTOs.RequestDTOs
{
    public class CreateRequestDTO
    {
        public int ProductId { get; set; }
        public int BatchId { get; set; }
        public string? RequestMessage { get; set; }
        public int FromBranch { get; set; }
        public int ToBranch { get; set; }
        public string? DeliveryType { get; set; }
        public List<CreateRequestItemDTO> Items { get; set; } = new();
    }
}