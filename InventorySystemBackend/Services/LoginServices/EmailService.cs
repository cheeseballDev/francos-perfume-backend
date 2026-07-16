using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace InventorySystemBackend.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration configuration;

        public EmailService(IConfiguration configuration)
        {
            this.configuration = configuration;
        }

        public async Task SendOTPAsync(string recipientEmail, string recipientName, string otp)
        {
            var email = new MimeMessage();

            email.From.Add(new MailboxAddress(
                configuration["EmailSettings:DisplayName"] ?? string.Empty,
                configuration["EmailSettings:Email"] ?? string.Empty));

            email.To.Add(new MailboxAddress(
                recipientName ?? string.Empty,
                recipientEmail ?? string.Empty));

            email.Subject = "Your Verification Code";

            email.Body = new TextPart("html")
            {
                Text =
                $@"
                <h2>Login Verification</h2>

                <p>Hello {recipientName},</p>

                <p>Your One-Time Password is:</p>

                <h1>{otp}</h1>

                <p>This code expires in <b>5 minutes</b>.</p>

                <br/>

                <small>
                If you did not attempt to login, you may ignore this email.
                </small>
                "
            };

            using var smtp = new SmtpClient();

            await smtp.ConnectAsync(
                configuration["EmailSettings:Host"] ?? string.Empty,
                int.Parse(configuration["EmailSettings:Port"] ?? "0"),
                SecureSocketOptions.StartTls);

            await smtp.AuthenticateAsync(
                configuration["EmailSettings:Email"] ?? string.Empty,
                configuration["EmailSettings:AppPassword"] ?? string.Empty);

            await smtp.SendAsync(email);

            await smtp.DisconnectAsync(true);
        }
    }
}