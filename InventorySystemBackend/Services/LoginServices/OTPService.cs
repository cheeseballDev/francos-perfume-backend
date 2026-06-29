using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.LoginDTOs;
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

        public async Task<LoginResponseModel?> VerifyOTP(OTPDTO request)
        {
            if (string.IsNullOrWhiteSpace(request.email) ||
                string.IsNullOrWhiteSpace(request.otp))
                return null;

            var account = await dbContext.EmployeeAuths
                .FirstOrDefaultAsync(x =>
                    x.email == request.email);

            if (account == null)
                return null;

            var employee = await dbContext.EmployeeProfiles
                .Include(x => x.Branch)
                .FirstOrDefaultAsync(x =>
                    x.employee_id == account.employee_id);

            if (employee == null)
                return null;

            var otp = await dbContext.OTP
                .Where(x =>
                    x.employee_id == employee.employee_id &&
                    !x.is_used)
                .OrderByDescending(x => x.created_at)
                .FirstOrDefaultAsync();

            if (otp == null)
                return null;

            if (otp.expiry < DateTime.UtcNow)
                return null;

            if (otp.otp_code != request.otp)
                return null;

            otp.is_used = true;

            await dbContext.SaveChangesAsync();

            var token = JWTGenerationService.GenerateJWT(account, employee);

            return new LoginResponseModel
            {
                accessToken = token,
                email = account.email,
                role = account.employee_role,
                branch_id = employee.branch_id,
                requiresOTP = false,
                requiresPasswordChange = false
            };
        }
    }
}
