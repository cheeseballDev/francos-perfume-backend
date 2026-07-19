using System;

namespace InventorySystemBackend.DTOs.EmployeeDTOs
{
    public class DisplayEmployeeProfileDTO
    {
        public int EmployeeId { get; set; }
        public string? EmployeeDisplayId { get; set; }
        public int BranchId { get; set; }
        public string? BranchDisplayId { get; set; }
        public string? EmployeeFullName { get; set; }
        public string? ContactNumber { get; set; }
        public string? Address { get; set; }
        public string? EmployeeShift { get; set; }
        public DateTime AccountCreated { get; set; }
        public string? EmployeeImageUrl { get; set; }

        // --- NEW COLUMNS ADDED HERE ---
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? MiddleName { get; set; }

        // Data pulled from the joined Auth table
        public string? Email { get; set; }
        public string? EmployeeRole { get; set; }
    }
}