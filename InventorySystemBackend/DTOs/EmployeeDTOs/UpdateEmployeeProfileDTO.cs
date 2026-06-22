namespace InventorySystemBackend.DTOs.EmployeeDTOs
{
    public class UpdateEmployeeProfileDTO
    {
        public int branch_id { get; set; }
        public string? contact_number { get; set; }
        public string? address { get; set; }
        public string? first_name { get; set; }
        public string? middle_name { get; set; }
        public string? last_name { get; set; }
        public string? employee_shift { get; set; }
        public string? employee_image_url { get; set; }

    }
}
