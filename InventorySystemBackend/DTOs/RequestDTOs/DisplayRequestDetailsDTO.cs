namespace InventorySystemBackend.DTOs.RequestDTOs
{
    public class DisplayRequestDetailsDTO
    {
        public int request_id { get; set; }
        public string request_display_id { get; set; }
        public int from_branch_id { get; set; }
        public int to_branch_id { get; set; }

        public string requested_from { get; set; }
        public string delivered_to { get; set; }

        public string employee_display_id { get; set; }

        public string request_status { get; set; }

        public string? request_message { get; set; }
        public string? request_comment { get; set; }

        public DateTime request_date_submitted { get; set; }

        public List<DisplayRequestItemDetailsDTO> items { get; set; }

        public List<DisplayRequestApprovalDetailsDTO> approvals { get; set; }
    }
}
