namespace InventorySystemBackend.DTOs.EmployeeDTOs
{
    public class UpdateEmployeeAuthDTO
    {
        public required string Email { get; set; }
        public required string EmployeeRole { get; set; }
        public required string PasswordStatus { get; set; }
    }
}