namespace InventorySystemBackend.DTOs.RequestDTOs
{
    public class DisplayRequestDetailsDTO
    {
        public int RequestId { get; set; }
        public int FromBranchId { get; set; }
        public int ToBranchId { get; set; }
        public string RequestDisplayId { get; set; } = string.Empty;
        public string DeliveryDisplayId { get; set; } = string.Empty;
        public string RequestedFrom { get; set; } = string.Empty;
        public string DeliveredTo { get; set; } = string.Empty;
        public int RequestorEmployeeId { get; set; }
        public string EmployeeDisplayId { get; set; } = string.Empty;
        public string EmployeeName { get; set; } = string.Empty;
        public string RequestStatus { get; set; } = string.Empty;
        public string RequestDirection { get; set; } = string.Empty;
        public string RequestMessage { get; set; } = string.Empty;
        public string RequestComment { get; set; } = string.Empty;
        public DateTime RequestDateSubmitted { get; set; }
        public List<DisplayRequestItemDetailsDTO> Items { get; set; } = new List<DisplayRequestItemDetailsDTO>();
        public List<DisplayRequestApprovalDetailsDTO> Approvals { get; set; } = new List<DisplayRequestApprovalDetailsDTO>();
    }
}