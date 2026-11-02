using InventorySystemBackend.Models.Entities;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace InventorySystemBackend.Services.LoginServices
{
    public class JWTGenerationService
    {
        private readonly IConfiguration configuration;
        public JWTGenerationService(IConfiguration configuration)
        {
            this.configuration = configuration;
        }

        public string GenerateJWT(EmployeeAuths account, AccountProfiles employee)
        {
            var claims = new List<Claim>
            {
                new Claim("employee_email", account.Email ?? string.Empty),
                new Claim(ClaimTypes.Role, account.EmployeeRole ?? string.Empty),
                new Claim("branch_id", employee.BranchId.ToString()),
                new Claim("branch_display_id", employee.Branch?.BranchDisplayId ?? string.Empty),
                new Claim("branch_location", employee.Branch?.BranchLocation ?? string.Empty),
                new Claim("employee_id", employee.EmployeeId.ToString()),
                new Claim("employee_display_id", employee.EmployeeDisplayId ?? string.Empty),
                new Claim("employee_name", String.Concat(employee.LastName, ", ", employee.FirstName) ?? string.Empty),
                new Claim("token_version", account.TokenVersion.ToString())
            };

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(
                    configuration["JwtConfig:Key"] ?? string.Empty));

            var creds = new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: configuration["JwtConfig:Issuer"],
                audience: configuration["JwtConfig:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(24),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler()
                .WriteToken(token);
        }

        public string GeneratePasswordResetToken(EmployeeAuths account, AccountProfiles employee)
        {
            var claims = new List<Claim>
            {
                new Claim("employee_email", account.Email ?? string.Empty),
                new Claim("employee_id", employee.EmployeeId.ToString()),
                new Claim("purpose", "password_reset")
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(configuration["JwtConfig:Key"] ?? string.Empty));

            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: configuration["JwtConfig:Issuer"],
                audience: configuration["JwtConfig:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddMinutes(15),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
