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

        public string GenerateJWT(EmployeeAuths account, EmployeeProfiles employee)
        {
            var claims = new List<Claim>
            {
                new Claim("employee_email", account.email),
                new Claim(ClaimTypes.Role, account.employee_role),
                new Claim("branch_id", employee.branch_id.ToString()),
                new Claim("branch_display_id", employee.Branch.branch_display_id),
                new Claim("employee_id", employee.employee_id.ToString()),
                new Claim("employee_display_id", employee.employee_display_id),
                new Claim("employee_name", employee.employee_full_name)
            };

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(
                    configuration["JwtConfig:Key"]));

            var creds = new SigningCredentials(
                key,
                SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: configuration["JwtConfig:Issuer"],
                audience: configuration["JwtConfig:Audience"],
                claims: claims,
                expires: DateTime.UtcNow.AddHours(2),
                signingCredentials: creds);

            return new JwtSecurityTokenHandler()
                .WriteToken(token);
        }
    }
}
