namespace InventorySystemBackend.DTOs.AuthDTOs
{
    public class PasswordResetTokenDTO
    {
        public string Token { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
    }
}
