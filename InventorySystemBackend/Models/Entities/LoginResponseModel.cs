public class LoginResponseModel
{
    public int EmployeeId { get; set; } 
    public string Email { get; set; } = string.Empty;
    public string AccessToken { get; set; } = string.Empty;
    public string? Role { get; set; }
    public int BranchId { get; set; }
    public string? BranchLocation { get; set; }
    public bool RequiresPasswordChange { get; set; }
    public bool RequiresOtp { get; set; }
    public string? Message { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
}