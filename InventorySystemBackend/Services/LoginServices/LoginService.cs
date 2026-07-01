using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.LoginDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace InventorySystemBackend.Services.LoginServices
{
    public class LoginService
    {
        private readonly DatabaseContext dbContext;
        private readonly IConfiguration configuration;
        private readonly IEmailService emailService;
        //JWTGenerationService is here temporarily
        private readonly JWTGenerationService jwtGenerationService;

        
        public LoginService(DatabaseContext dbContext, IConfiguration configuration, IEmailService emailService, JWTGenerationService jwtGenerationService)
        {
            this.dbContext = dbContext;
            this.configuration = configuration;
            this.emailService = emailService;
            this.jwtGenerationService = jwtGenerationService;
        }

        public async Task<LoginResponseModel?> Login(LoginDTO login)
        {
            if (string.IsNullOrWhiteSpace(login.email) ||
                string.IsNullOrWhiteSpace(login.password))
                return null;

            var account = await dbContext.EmployeeAuths
                .FirstOrDefaultAsync(x => x.email == login.email);

            if (account == null)
                return null;

            if (account.account_status == "archived")
                return null;

            var hasher = new PasswordHasher<object>();

            var result = hasher.VerifyHashedPassword(
                null,
                account.password_hash,
                login.password);

            if (result == PasswordVerificationResult.Failed)
                return null;

            var employee = await dbContext.EmployeeProfiles
                .Include(x => x.Branch)
                .FirstOrDefaultAsync(x =>
                    x.employee_id == account.employee_id);

            if (employee == null)
                return null;

            if (account.password_status == "temporary")
            {
                if (string.IsNullOrWhiteSpace(login.newPassword))
                {
                    return new LoginResponseModel
                    {
                        email = account.email,
                        requiresPasswordChange = true
                    };
                }

                account.password_hash =
                    hasher.HashPassword(null, login.newPassword);

                account.password_status = "active";

                await dbContext.SaveChangesAsync();
            }

            var token = jwtGenerationService.GenerateJWT(account, employee);

            //Currently disabled so that login immediately returns a token without requiring OTP verification
            /*
            var oldOtps = await dbContext.OTP
                .Where(x => x.employee_id == employee.employee_id && !x.is_used)
                .ToListAsync();

            dbContext.OTP.RemoveRange(oldOtps);

            var code = Random.Shared.Next(100000, 999999).ToString();

            dbContext.OTP.Add(new OTP
            {
                employee_id = employee.employee_id,
                otp_code = code,
                expiry = DateTime.UtcNow.AddMinutes(5),
                is_used = false
            });

            await dbContext.SaveChangesAsync();

            await dbContext.SaveChangesAsync();

            await emailService.SendOTPAsync(
                account.email,
                employee.employee_full_name,
                code);
            */
            return new LoginResponseModel
            {
                accessToken = token,
                email = account.email,
                role = account.employee_role,
                //requiresOTP = true,
                requiresPasswordChange = false,
                //message = "OTP sent to your email."
            };            
        }
    }
}

