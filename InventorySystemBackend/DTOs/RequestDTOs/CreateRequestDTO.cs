using InventorySystemBackend.DTOs.POSDTOs;
using InventorySystemBackend.Models.Entities;

namespace InventorySystemBackend.DTOs.RequestDTOs
{
    public class CreateRequestDTO
    {
        public string? RequestMessage { get; set; }
        public string FromBranch { get; set; }
        public string ToBranch { get; set; }
        //commented out just in case this could be used in the future
        //public string? DeliveryType { get; set; }
        public List<CreateRequestItemDTO> Items { get; set; } = new();
    }
}