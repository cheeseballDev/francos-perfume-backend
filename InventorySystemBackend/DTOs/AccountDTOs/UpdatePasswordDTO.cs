namespace InventorySystemBackend.DTOs.EmployeeDTOs
{
    public class UpdatePasswordDTO
    {
        public required string OldPassword { get; set; }
        public required string NewPassword { get; set; }
    }
}