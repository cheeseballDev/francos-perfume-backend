namespace InventorySystemBackend.DTOs.EmployeeDTOs
{
    public class AddEmployeeDTO
    {
        public required string first_name { get; set; }
        public required string last_name { get; set; }
        public string? middle_name { get; set; }

        public int branch_id { get; set; }

        public required string email { get; set; }
        public required string contact_number { get; set; }
        public required string address { get; set; }

        public required string employee_role { get; set; }
        public required string employee_shift { get; set; }

        // Removed 'required' to allow empty strings from the frontend without triggering model state validation failures
        public string? employee_image_url { get; set; }
    }
}