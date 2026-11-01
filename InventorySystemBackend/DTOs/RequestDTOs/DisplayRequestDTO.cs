namespace InventorySystemBackend.DTOs.RequestDTOs
{
    public class DisplayRequestDTO
    {
        public int RequestId { get; set; }
        public string RequestDisplayId { get; set; } = string.Empty;
        public string DeliveryDisplayId { get; set; } = string.Empty;
        public int FromBranchId { get; set; }
        public int ToBranchId { get; set; }
        public string RequestedFrom { get; set; } = string.Empty;
        public string DeliveredTo { get; set; } = string.Empty;
        public string EmployeeDisplayId { get; set; } = string.Empty;
        public int RequestorEmployeeId { get; set; }
        public string EmployeeName { get; set; } = string.Empty;
        public string RequestStatus { get; set; } = string.Empty;
        public string RequestStage { get; set; } = string.Empty;
        public string RequestDirection { get; set; } = string.Empty;
        public string? RequestMessage { get; set; }
        public string? RequestComment { get; set; }
        public DateTime RequestDateSubmitted { get; set; }
        public int ItemCount { get; set; }
    }
}