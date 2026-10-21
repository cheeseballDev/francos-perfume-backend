using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.AuthDTOs;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.LoginServices
{
    public class OTPService
    {
        private readonly DatabaseContext dbContext;
        private readonly JWTGenerationService JWTGenerationService;

        public OTPService(DatabaseContext dbContext, JWTGenerationService jwtGenerationService)
        {
            this.dbContext = dbContext;
            this.JWTGenerationService = jwtGenerationService;
        }

        public async Task<ServiceResult> VerifyOTP(OTPDTO request)
        {
            if (string.IsNullOrWhiteSpace(request.Email) ||
                string.IsNullOrWhiteSpace(request.Otp))
                return ServiceResult.Fail("Fill up all fields");

            var account = await dbContext.EmployeeAuths
                .FirstOrDefaultAsync(x =>
                    x.Email == request.Email);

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

            if (otp.OtpCode != request.Otp)
                return ServiceResult.Fail("Invalid OTP");

            otp.IsUsed = true;

            await dbContext.SaveChangesAsync();

            var token = JWTGenerationService.GenerateJWT(account, employee);

            return ServiceResult.Ok(new LoginResponseModel
            {
                AccessToken = token,
                Email = account.Email,
                Role = account.EmployeeRole,
                BranchId = employee.BranchId,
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

            if (otp == null || otp.Expiry < DateTime.UtcNow || otp.OtpCode != request.Otp)
                return ServiceResult.Fail("Invalid OTP");

            otp.IsUsed = true;
            await dbContext.SaveChangesAsync();

            return ServiceResult.Ok(JWTGenerationService.GeneratePasswordResetToken(account, employee));
        }
    }
}
