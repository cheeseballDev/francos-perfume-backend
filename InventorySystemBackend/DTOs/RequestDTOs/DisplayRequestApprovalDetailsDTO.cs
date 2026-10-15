namespace InventorySystemBackend.DTOs.RequestDTOs
{
    public class DisplayRequestApprovalDetailsDTO
    {
        public string Stage { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;

        public string? Remarks { get; set; }

        public DateTime? ApprovedAt { get; set; }

        public string? ApproverId { get; set; }
        public string? ApproverName { get; set; }
        public string RequesterEmployeeId { get; set; } = string.Empty;
        public string RequesterEmployeeRole { get; set; } = string.Empty;
        public string FromBranchName { get; set; } = string.Empty;
        public string ToBranchName { get; set; } = string.Empty;
    }
}