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
        private readonly string[] excludedOtpRoles = {"ADMIN", "OWNER", "MANAGER"};


        public LoginService(DatabaseContext dbContext, IConfiguration configuration, IEmailService emailService, JWTGenerationService jwtGenerationService)
        {
            this.dbContext = dbContext;
            this.configuration = configuration;
            this.emailService = emailService;
            this.jwtGenerationService = jwtGenerationService;
        }

        public async Task<ServiceResult> Login(LoginDTO login)
        {
            if (string.IsNullOrWhiteSpace(login.Email) || string.IsNullOrWhiteSpace(login.Password))
                return ServiceResult.Fail("Fill up all fields");

            var normalizedEmail = login.Email.Trim().ToLower();

            var account = await dbContext.EmployeeAuths
                .FirstOrDefaultAsync(x => x.Email != null && x.Email.ToLower() == normalizedEmail);

            if (account == null)
                return ServiceResult.Fail("Invalid credentials");

            if (string.IsNullOrEmpty(account.PasswordHash))
                return ServiceResult.Fail("Invalid credentials");

            var hasher = new PasswordHasher<object>();
            var phUser = new object();

            var result = hasher.VerifyHashedPassword(phUser, account.PasswordHash, login.Password);

            if (result == PasswordVerificationResult.Failed)
                return ServiceResult.Fail("Invalid credentials");

            if (account.AccountStatus == "ARCHIVED")
                return ServiceResult.Fail("Account is archived");

            if (account.AccountStatus == "DEACTIVATED")
                return ServiceResult.Fail("Account is deactivated");


            var employee = await dbContext.EmployeeProfiles
                .Include(x => x.Branch)
                .FirstOrDefaultAsync(x => x.EmployeeId == account.EmployeeId);

            if (employee == null)
                return ServiceResult.Fail("Invalid credentials");

            if (account.PasswordStatus == "TEMPORARY")
            {
                if (string.IsNullOrWhiteSpace(login.NewPassword))
                {
                    return ServiceResult.Ok(new LoginResponseModel
                    {
                        EmployeeId = employee.EmployeeId,
                        Email = account.Email,
                        Role = account.EmployeeRole,
                        BranchId = employee.BranchId,
                        RequiresPasswordChange = true,
                        FirstName = employee.FirstName,
                        LastName = employee.LastName
                    });
                }

                account.PasswordHash = hasher.HashPassword(phUser, login.NewPassword);
                account.PasswordStatus = "ACTIVE";
                await dbContext.SaveChangesAsync();
            }

            //bool exempted = !string.IsNullOrEmpty(account.EmployeeRole) && excludedOtpRoles.Contains(account.EmployeeRole.Trim().ToUpper());

            var otpDomains = configuration.GetSection("OtpSettings:Domains").Get<string[]>() ?? Array.Empty<string>();
            var requiresOtp = otpDomains.Length == 0
                || otpDomains.Any(domain => account.Email.EndsWith("@" + domain, StringComparison.OrdinalIgnoreCase));

            if (requiresOtp)
            {
                var oldOtps = await dbContext.OTP
                    .Where(x => x.EmployeeId == employee.EmployeeId && !x.IsUsed)
                    .ToListAsync();
                oldOtps.ForEach(x => x.IsUsed = true);

                var otpCode = System.Security.Cryptography.RandomNumberGenerator.GetInt32(100000, 1000000).ToString();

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

                return ServiceResult.Ok(new LoginResponseModel
                {
                    EmployeeId = employee.EmployeeId,
                    Email = account.Email,
                    Role = account.EmployeeRole,
                    BranchId = employee.BranchId,
                    BranchLocation = employee.Branch?.BranchLocation,
                    RequiresOtp = true,
                    RequiresPasswordChange = false,
                    FirstName = employee.FirstName,
                    LastName = employee.LastName
                });
            }


            var token = jwtGenerationService.GenerateJWT(account, employee);
            return ServiceResult.Ok(new LoginResponseModel
            {
                EmployeeId = employee.EmployeeId,
                AccessToken = token,
                Email = account.Email,
                Role = account.EmployeeRole,
                BranchId = employee.BranchId,
                BranchLocation = employee.Branch?.BranchLocation,
                RequiresOtp = false,
                RequiresPasswordChange = false,
                FirstName = employee.FirstName,
                LastName = employee.LastName
            });
        }
    }
}