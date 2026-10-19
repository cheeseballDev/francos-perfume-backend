namespace InventorySystemBackend.Services
{
    public interface IEmailService
    {
        Task SendOTPAsync(string recipientEmail, string recipientName, string otp);
    }
}