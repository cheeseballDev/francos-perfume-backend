namespace InventorySystemBackend.DTOs.RequestDTOs
{
    public class DisplayRequestApprovalDetailsDTO
    {
        public string stage { get; set; }
        public string status { get; set; }

        public string? remarks { get; set; }

        public DateTime? approved_at { get; set; }

        public string? approver { get; set; }
    }
}
