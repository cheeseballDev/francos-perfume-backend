using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.AuthDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using InventorySystemBackend.Services;
using System.Text;


namespace InventorySystemBackend.Services.AuthServices
{
    public class ForgotPasswordService
    {
        private readonly DatabaseContext dbContext;
        private readonly IEmailService emailService;
        private readonly IConfiguration configuration;
        public ForgotPasswordService(DatabaseContext dbContext, IEmailService emailService, IConfiguration configuration)
        {
            this.dbContext = dbContext;
            this.emailService = emailService;
            this.configuration = configuration;
        }

        public async Task<ServiceResult> SendForgotPasswordOtpAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return ServiceResult.Fail("Fill up this field.");

            var normalizedEmail = email.Trim().ToLower();
            var account = await dbContext.EmployeeAuths
                .FirstOrDefaultAsync(x => x.Email != null && x.Email.ToLower() == normalizedEmail);

            if (account == null || account.AccountStatus == "ARCHIVED" || account.PasswordStatus == "DEACTIVATED")
                return ServiceResult.Fail("If that email is registered, we sent a code");

            var employee = await dbContext.EmployeeProfiles
                .FirstOrDefaultAsync(x => x.EmployeeId == account.EmployeeId);

            if (employee == null)
                return ServiceResult.Fail("Employee not found.");

            var oldOtps = await dbContext.OTP
                .Where(x => x.EmployeeId == employee.EmployeeId && !x.IsUsed)
                .ToListAsync();
            oldOtps.ForEach(x => x.IsUsed = true);

            var otpCode = new Random().Next(100000, 999999).ToString();

            var otpEntity = new OTP
            {
                EmployeeId = employee.EmployeeId,
                OtpCode = otpCode,
                Expiry = DateTime.UtcNow.AddMinutes(5),
                CreatedAt = DateTime.UtcNow,
                IsUsed = false
            };

            dbContext.OTP.Add(otpEntity);
            await dbContext.SaveChangesAsync();

            string fullName = $"{employee.FirstName} {employee.LastName}";

            try
            {
                await emailService.SendOTPAsync(account.Email, fullName, otpCode);
            }
            catch
            {
                return ServiceResult.Fail("Failed to send the verification email. Please try again later");
            }

            return ServiceResult.Ok("OTP sent");
        }

        public async Task<ServiceResult> ChangePassword(ChangePasswordDTO dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Email) || string.IsNullOrWhiteSpace(dto.NewPassword))
                return ServiceResult.Fail("All required fields must be filled out");

            if (string.IsNullOrWhiteSpace(dto.ResetToken))
                return ServiceResult.Fail("Password reset token is missing");

            var normalizedEmail = dto.Email.Trim().ToLower();

            var account = await dbContext.EmployeeAuths
                .FirstOrDefaultAsync(x => x.Email != null && x.Email.ToLower() == normalizedEmail);

            if (account == null)
                return ServiceResult.Fail("Account not found");

            var tokenHandler = new JwtSecurityTokenHandler();
            try
            {
                var key = Encoding.UTF8.GetBytes(configuration["JwtConfig:Key"] ?? string.Empty);
                tokenHandler.ValidateToken(dto.ResetToken, new TokenValidationParameters
                {
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(key),
                    ValidateIssuer = true,
                    ValidIssuer = configuration["JwtConfig:Issuer"],
                    ValidateAudience = true,
                    ValidAudience = configuration["JwtConfig:Audience"],
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                }, out SecurityToken validatedToken);

                var jwtToken = (JwtSecurityToken)validatedToken;
                var purpose = jwtToken.Claims.FirstOrDefault(x => x.Type == "purpose")?.Value;
                var tokenEmail = jwtToken.Claims.FirstOrDefault(x => x.Type == "employee_email")?.Value;

                if (purpose != "password_reset" || tokenEmail?.ToLower() != normalizedEmail)
                    return ServiceResult.Fail("Invalid email for password change.");
            }
            catch
            {
                return ServiceResult.Fail("Password change failed.");
            }

            var hasher = new PasswordHasher<object>();
            account.PasswordHash = hasher.HashPassword(new object(), dto.NewPassword);
            account.PasswordStatus = "ACTIVE";

            await dbContext.SaveChangesAsync();
            return ServiceResult.Ok("Password changed successfully.");
        }
    }
}
