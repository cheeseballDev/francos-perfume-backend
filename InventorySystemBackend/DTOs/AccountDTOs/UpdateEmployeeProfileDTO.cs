namespace InventorySystemBackend.DTOs.EmployeeDTOs
{
    public class UpdateEmployeeProfileDTO
    {
        public string? BranchLocation { get; set; }
        public string? ContactNumber { get; set; }
        public string? Address { get; set; }
        public string? FirstName { get; set; }
        public string? MiddleName { get; set; }
        public string? LastName { get; set; }
        public string? Email { get; set; }
        public string? EmployeeShift { get; set; }
        public string? EmployeeRole { get; set; }
        public string? EmployeeImageUrl { get; set; }
    }
}