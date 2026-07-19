public class LoginResponseModel
{
    public int employeeId { get; set; } 
    public string email { get; set; } = string.Empty;
    public string accessToken { get; set; } = string.Empty;
    public string? role { get; set; }
    public int branchId { get; set; }
    public bool requiresPasswordChange { get; set; }
    public bool requiresOTP { get; set; }
    public string? message { get; set; }
}