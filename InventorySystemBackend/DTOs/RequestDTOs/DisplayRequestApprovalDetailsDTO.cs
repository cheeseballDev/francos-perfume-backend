namespace InventorySystemBackend.DTOs.RequestDTOs
{
    public class DisplayRequestApprovalDetailsDTO
    {
        public string Stage { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;

        public string? Remarks { get; set; }

        public DateTime? ApprovedAt { get; set; }

        public string? Approver { get; set; }
    }
}