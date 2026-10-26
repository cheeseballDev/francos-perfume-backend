using System.Net.Http.Json;

namespace InventorySystemBackend.Services
{
    // Sends email through Brevo's HTTPS API (port 443).
    // Railway blocks outbound SMTP on Free/Trial/Hobby plans, so MailKit/SMTP times out there.
    public class EmailService : IEmailService
    {
        private readonly IConfiguration configuration;
        private readonly IHttpClientFactory httpClientFactory;
        private readonly ILogger<EmailService> logger;

        public EmailService(IConfiguration configuration, IHttpClientFactory httpClientFactory, ILogger<EmailService> logger)
        {
            this.configuration = configuration;
            this.httpClientFactory = httpClientFactory;
            this.logger = logger;
        }

        public async Task SendOTPAsync(string recipientEmail, string recipientName, string otp)
        {
            var apiKey = configuration["EmailSettings:BrevoApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new InvalidOperationException("EmailSettings:BrevoApiKey is not configured.");

            var body = new
            {
                sender = new
                {
                    name = configuration["EmailSettings:DisplayName"] ?? "OneFrancoScentHub",
                    email = configuration["EmailSettings:Email"]   // must be a verified sender in Brevo
                },
                to = new[] { new { email = recipientEmail, name = recipientName } },
                subject = "Your Verification Code",
                htmlContent = $@"
                    <h2>Verification Code</h2>
                    <p>Hello {System.Net.WebUtility.HtmlEncode(recipientName)},</p>
                    <p>Your One-Time Password is:</p>
                    <h1 style=""letter-spacing:4px"">{otp}</h1>
                    <p>This code expires in <b>5 minutes</b>.</p>
                    <br/>
                    <small>If you did not request this code, you can ignore this email.</small>"
            };

            var client = httpClientFactory.CreateClient("Brevo");
            using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email")
            {
                Content = JsonContent.Create(body)
            };
            request.Headers.Add("api-key", apiKey);
            request.Headers.Add("accept", "application/json");

            using var response = await client.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync();
                logger.LogError("Brevo send failed ({Status}): {Error}", (int)response.StatusCode, error);
                throw new InvalidOperationException("Failed to send the verification email.");
            }
        }
    }
}