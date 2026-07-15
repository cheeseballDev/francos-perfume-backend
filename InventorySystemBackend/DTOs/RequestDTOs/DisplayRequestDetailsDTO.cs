namespace InventorySystemBackend.DTOs.RequestDTOs
{
    public class DisplayRequestDetailsDTO
    {
        public int RequestId { get; set; }
        public string RequestDisplayId { get; set; }
        public int FromBranchId { get; set; }
        public int ToBranchId { get; set; }

        public string RequestedFrom { get; set; }
        public string DeliveredTo { get; set; }

        public string EmployeeDisplayId { get; set; }

        public string RequestStatus { get; set; }

        public string? RequestMessage { get; set; }
        public string? RequestComment { get; set; }

        public DateTime RequestDateSubmitted { get; set; }

        public List<DisplayRequestItemDetailsDTO> Items { get; set; }

        public List<DisplayRequestApprovalDetailsDTO> Approvals { get; set; }
    }
}