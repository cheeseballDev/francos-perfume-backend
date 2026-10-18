using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.AuthDTOs;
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
            if (string.IsNullOrWhiteSpace(login.Email) || string.IsNullOrWhiteSpace(login.Password))
                return null;

            var normalizedEmail = login.Email.Trim().ToLower();

            var account = await dbContext.EmployeeAuths
                .FirstOrDefaultAsync(x => x.Email != null && x.Email.ToLower() == normalizedEmail);

            if (account == null)
                return null;

            if (account.AccountStatus == "ARCHIVED")
                return null;

            var hasher = new PasswordHasher<object>();
            var phUser = new object();

            if (string.IsNullOrEmpty(account.PasswordHash))
                return null;

            var result = hasher.VerifyHashedPassword(phUser, account.PasswordHash, login.Password);

            if (result == PasswordVerificationResult.Failed)
                return null;

            var employee = await dbContext.EmployeeProfiles
                .Include(x => x.Branch)
                .FirstOrDefaultAsync(x => x.EmployeeId == account.EmployeeId);

            if (employee == null)
                return null;

            if (account.PasswordStatus == "TEMPORARY")
            {
                if (string.IsNullOrWhiteSpace(login.NewPassword))
                {
                    return new LoginResponseModel
                    {
                        EmployeeId = employee.EmployeeId,
                        Email = account.Email,
                        Role = account.EmployeeRole,
                        BranchId = employee.BranchId,
                        RequiresPasswordChange = true,
                        FirstName = employee.FirstName, 
                        LastName = employee.LastName
                    };
                }

                account.PasswordHash = hasher.HashPassword(phUser, login.NewPassword);
                account.PasswordStatus = "ACTIVE";
                await dbContext.SaveChangesAsync();
            }

            /*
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
            */

            var token = jwtGenerationService.GenerateJWT(account, employee);
            return new LoginResponseModel
            {
                EmployeeId = employee.EmployeeId,
                AccessToken = token,
                Email = account.Email,
                Role = account.EmployeeRole,
                BranchId = employee.BranchId,
                BranchLocation = employee.Branch.BranchLocation,
                //RequiresOtp = true,
                RequiresPasswordChange = false,
            };
        }
    }
}