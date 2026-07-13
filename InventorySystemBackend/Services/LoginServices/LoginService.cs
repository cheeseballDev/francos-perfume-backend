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
            Console.WriteLine($"Email received from React: '{login.email}'");
            Console.WriteLine($"Password received from React: '{login.password}'");

            if (string.IsNullOrWhiteSpace(login.email) || string.IsNullOrWhiteSpace(login.password))
            {
                Console.WriteLine("REJECTED: The frontend sent a blank email or password.");
                return null;
            }

            // Standardize the email to prevent PostgreSQL case-sensitivity and trailing space errors
            var normalizedEmail = login.email.Trim().ToLower();

            var account = await dbContext.EmployeeAuths
                .FirstOrDefaultAsync(x => x.email.ToLower() == normalizedEmail);

            if (account == null)
            {
                Console.WriteLine($"REJECTED: Could not find any account in the database with the email '{normalizedEmail}'.");
                return null;
            }

            if (account.account_status == "archived")
            {
                Console.WriteLine("REJECTED: Account is archived.");
                return null;
            }

            var hasher = new PasswordHasher<object>();
            var result = hasher.VerifyHashedPassword(null, account.password_hash, login.password);

            if (result == PasswordVerificationResult.Failed)
            {
                Console.WriteLine("REJECTED: The email was found, but the password hash in the database does not match the password provided.");
                return null;
            }

            var employee = await dbContext.EmployeeProfiles
                .Include(x => x.Branch)
                .FirstOrDefaultAsync(x => x.employee_id == account.employee_id);

            if (employee == null)
            {
                Console.WriteLine("REJECTED: Auth record exists, but the Employee Profile is missing.");
                return null;
            }

            Console.WriteLine("SUCCESS: Credentials verified. Processing login...");

            if (account.password_status == "temporary")
            {
                if (!string.IsNullOrWhiteSpace(login.newPassword))
                {
                    account.password_hash = hasher.HashPassword(null, login.newPassword);
                    account.password_status = "active";
                    await dbContext.SaveChangesAsync();
                }

                // TEMPORARILY DISABLED: Allow bypass for testing
                // if (string.IsNullOrWhiteSpace(login.newPassword))
                // {
                //     return new LoginResponseModel
                //     {
                //         email = account.email,
                //         requiresPasswordChange = true
                //     };
                // }
            }

            var token = jwtGenerationService.GenerateJWT(account, employee);

            Console.WriteLine("--- LOGIN DIAGNOSTIC END ---\n");

            return new LoginResponseModel
            {
                employee_id = employee.employee_id,
                accessToken = token,
                email = account.email,
                role = account.employee_role,
                branch_id = employee.branch_id,
                requiresPasswordChange = false,
            };
        }
    }
}

