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
            Console.WriteLine("\n--- LOGIN DIAGNOSTIC START ---");
            Console.WriteLine($"Email received from React: '{login.Email}'");
            Console.WriteLine($"Password received from React: '{login.Password}'");

            if (string.IsNullOrWhiteSpace(login.Email) || string.IsNullOrWhiteSpace(login.Password))
            {
                Console.WriteLine("REJECTED: The frontend sent a blank email or password.");
                return null;
            }

            var normalizedEmail = login.Email.Trim().ToLower();

            var account = await dbContext.EmployeeAuths
                .FirstOrDefaultAsync(x => x.Email != null && x.Email.ToLower() == normalizedEmail);

            if (account == null)
            {
                Console.WriteLine($"REJECTED: Could not find any account in the database with the email '{normalizedEmail}'.");
                return null;
            }

            if (account.AccountStatus == "archived")
            {
                Console.WriteLine("REJECTED: Account is archived.");
                return null;
            }

            var hasher = new PasswordHasher<object>();
            var phUser = new object();

            if (string.IsNullOrEmpty(account.PasswordHash))
            {
                Console.WriteLine("REJECTED: Account password hash is missing.");
                return null;
            }

            var result = hasher.VerifyHashedPassword(phUser, account.PasswordHash, login.Password);

            if (result == PasswordVerificationResult.Failed)
            {
                Console.WriteLine("REJECTED: The email was found, but the password hash in the database does not match the password provided.");
                return null;
            }

            var employee = await dbContext.EmployeeProfiles
                .Include(x => x.Branch)
                .FirstOrDefaultAsync(x => x.EmployeeId == account.EmployeeId);

            if (employee == null)
            {
                Console.WriteLine("REJECTED: Auth record exists, but the Employee Profile is missing.");
                return null;
            }

            Console.WriteLine("SUCCESS: Credentials verified. Processing login...");

            if (account.PasswordStatus == "temporary")
            {
                if (!string.IsNullOrWhiteSpace(login.NewPassword))
                {
                    account.PasswordHash = hasher.HashPassword(phUser, login.NewPassword);
                    account.PasswordStatus = "active";
                    await dbContext.SaveChangesAsync();
                }
            }

            var token = jwtGenerationService.GenerateJWT(account, employee);

            Console.WriteLine("--- LOGIN DIAGNOSTIC END ---\n");

            return new LoginResponseModel
            {
                employee_id = employee.EmployeeId,
                accessToken = token,
                email = account.Email,
                role = account.EmployeeRole,
                branch_id = employee.BranchId,
                requiresPasswordChange = false,
            };
        }
    }
}

