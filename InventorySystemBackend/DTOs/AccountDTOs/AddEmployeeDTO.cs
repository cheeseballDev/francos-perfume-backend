namespace InventorySystemBackend.DTOs.EmployeeDTOs
{
    public class AddEmployeeDTO
    {
        public required string FirstName { get; set; }
        public required string LastName { get; set; }
        public string? MiddleName { get; set; }

        public int BranchId { get; set; }

        public string BranchLocation { get; set; }

        public required string Email { get; set; }
        public required string ContactNumber { get; set; }
        public required string Address { get; set; }

        public required string EmployeeRole { get; set; }
        public required string EmployeeShift { get; set; }

        // Removed 'required' to allow empty strings from the frontend without triggering model state validation failures
        public string? EmployeeImageUrl { get; set; }
    }
}