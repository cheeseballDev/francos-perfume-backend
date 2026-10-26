using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.AuthDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.LoginServices
{
    public class OTPService
    {
        private readonly DatabaseContext dbContext;
        private readonly JWTGenerationService JWTGenerationService;
        private readonly IEmailService emailService;

        public OTPService(DatabaseContext dbContext, JWTGenerationService jwtGenerationService, IEmailService emailService)
        {
            this.dbContext = dbContext;
            this.JWTGenerationService = jwtGenerationService;
            this.emailService = emailService;
        }

        public async Task<ServiceResult> VerifyOTP(OTPDTO request)
        {
            if (string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Otp))
                return ServiceResult.Fail("Fill up all fields");

            var normalizedEmail = request.Email.Trim().ToLower();
            var account = await dbContext.EmployeeAuths
                .FirstOrDefaultAsync(x => x.Email != null && x.Email.ToLower() == normalizedEmail);

            if (account == null)
                return ServiceResult.Fail("Invalid credentials");

            var employee = await dbContext.EmployeeProfiles
                .Include(x => x.Branch)
                .FirstOrDefaultAsync(x =>
                    x.EmployeeId == account.EmployeeId);

            if (employee == null)
                return ServiceResult.Fail("Invalid credentials");

            var otp = await dbContext.OTP
                .Where(x =>
                    x.EmployeeId == employee.EmployeeId &&
                    !x.IsUsed)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync();

            if (otp == null)
                return ServiceResult.Fail("Invalid OTP");

            if (otp.Expiry < DateTime.UtcNow)
                return ServiceResult.Fail("OTP has expired");

            if (otp.Attempts >= 5) 
                return ServiceResult.Fail("Too many attempts. Request a new code");

            if (otp.OtpCode != request.Otp)
            {
                otp.Attempts++;
                await dbContext.SaveChangesAsync();
                return ServiceResult.Fail("Invalid OTP");
            }

            otp.IsUsed = true;

            await dbContext.SaveChangesAsync();

            var token = JWTGenerationService.GenerateJWT(account, employee);

            return ServiceResult.Ok(new LoginResponseModel
            {
                EmployeeId = employee.EmployeeId,
                AccessToken = token,
                Email = account.Email,
                Role = account.EmployeeRole,
                BranchId = employee.BranchId,
                BranchLocation = employee.Branch?.BranchLocation,
                FirstName = employee.FirstName,
                LastName = employee.LastName,
                RequiresOtp = false,
                RequiresPasswordChange = false
            });
        }

        public async Task<ServiceResult> VerifyOtpForPasswordResetAsync(ForgotPasswordOTPDTO request)
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Otp))
                return ServiceResult.Fail("Fill up all fields");

            var normalizedEmail = request.Email.Trim().ToLower();
            var account = await dbContext.EmployeeAuths
                .FirstOrDefaultAsync(x => x.Email != null && x.Email.ToLower() == normalizedEmail);

            if (account == null)
                return ServiceResult.Fail("Invalid credentials");

            var employee = await dbContext.EmployeeProfiles
                .FirstOrDefaultAsync(x => x.EmployeeId == account.EmployeeId);

            if (employee == null)
                return ServiceResult.Fail("Invalid credentials");

            var otp = await dbContext.OTP
                .Where(x => x.EmployeeId == employee.EmployeeId && !x.IsUsed)
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync();

            if (otp == null)
                return ServiceResult.Fail("Invalid OTP");

            if (otp.Expiry < DateTime.UtcNow)
                return ServiceResult.Fail("OTP has expired");

            if (otp.Attempts >= 5)
                return ServiceResult.Fail("Too many attempts. Request a new code");

            if (otp.OtpCode != request.Otp)
            {
                otp.Attempts++;
                await dbContext.SaveChangesAsync();
                return ServiceResult.Fail("Invalid OTP");
            }

            otp.IsUsed = true;
            await dbContext.SaveChangesAsync();

            return ServiceResult.Ok(new PasswordResetTokenDTO
            {
                Token = JWTGenerationService.GeneratePasswordResetToken(account, employee),
                FirstName = employee.FirstName,
                LastName = employee.LastName
            }); 
        }

        public async Task<ServiceResult> RegenerateOtpAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return ServiceResult.Fail("Email is required.");

            var normalizedEmail = email.Trim().ToLower();
            var account = await dbContext.EmployeeAuths
                .FirstOrDefaultAsync(x => x.Email != null && x.Email.ToLower() == normalizedEmail);

            if (account == null || account.AccountStatus == "ARCHIVED" || account.AccountStatus == "DEACTIVATED")
                return ServiceResult.Fail("Invalid account or email");

            var employee = await dbContext.EmployeeProfiles
                .FirstOrDefaultAsync(x => x.EmployeeId == account.EmployeeId);

            if (employee == null)
                return ServiceResult.Fail("Employee not found");

            var existingOtps = await dbContext.OTP
                .Where(x => x.EmployeeId == employee.EmployeeId && !x.IsUsed)
                .ToListAsync();

            foreach (var oldOtp in existingOtps)
            {
                oldOtp.IsUsed = true;
            }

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
            await emailService.SendOTPAsync(account.Email, fullName, otpCode);

            return ServiceResult.Ok("New OTP sent");
        }
    }
}