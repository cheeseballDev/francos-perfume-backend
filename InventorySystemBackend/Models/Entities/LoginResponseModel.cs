public class LoginResponseModel
{
    public int employee_id { get; set; } 
    public required string email { get; set; }
    public string accessToken { get; set; }
    public string? role { get; set; }
    public int branch_id { get; set; }
    public bool requiresPasswordChange { get; set; }
    public bool requiresOTP { get; set; }
    public string? message { get; set; }
}