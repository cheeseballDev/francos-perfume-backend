namespace InventorySystemBackend.DTOs.RequestDTOs
{
    public class DisplayRequestApprovalDetailsDTO
    {
        public string Stage { get; set; }
        public string Status { get; set; }

        public string? Remarks { get; set; }

        public DateTime? ApprovedAt { get; set; }

        public string? Approver { get; set; }
    }
}