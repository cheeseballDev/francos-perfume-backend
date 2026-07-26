using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.EmployeeDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace InventorySystemBackend.Services.EmployeeServices
{
    public class AccountCreationService
    {
        private readonly DatabaseContext dbContext;
        private readonly IConfiguration configuration;

        public AccountCreationService(DatabaseContext dbContext, IConfiguration configuration)
        {
            this.dbContext = dbContext;
            this.configuration = configuration;
        }

        public async Task<ServiceResult> AddNewAccountAsync(AddEmployeeDTO dto, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var role = claims.Role;
                var user = claims.EmployeeDisplayId;
                var userBranch = claims.BranchDisplayId;


                if (await dbContext.EmployeeAuths.AnyAsync(x => x.Email == dto.Email))
                    return ServiceResult.Fail("Email already exists");

                var branch = await dbContext.Branches
                    .FirstOrDefaultAsync(b => b.BranchId == dto.BranchId);

                if (branch == null)
                {
                    return ServiceResult.Fail("Branch not found");
                }

                var employee = new EmployeeProfiles
                {
                    BranchId = dto.BranchId,
                    ContactNumber = dto.ContactNumber,
                    Address = dto.Address,
                    EmployeeShift = dto.EmployeeShift,
                    EmployeeImageUrl = dto.EmployeeImageUrl,
                    EmployeeFullName = $"{dto.FirstName.Trim()} {dto.MiddleName?.Trim()} {dto.LastName.Trim()}".Replace("  ", " "),

                    // --- ADD THESE EXACT LINES ---
                    FirstName = dto.FirstName,
                    LastName = dto.LastName,
                    MiddleName = dto.MiddleName,
                    BranchDisplayId = branch.BranchDisplayId // Assuming you queried 'branch' above this
                };

                dbContext.EmployeeProfiles.Add(employee);
                await dbContext.SaveChangesAsync();

                var tempPassword = configuration["DefaultPassword:Password"] ?? string.Empty;
                var hasher = new PasswordHasher<object>();
                var phUser = new object();
                var hashedPassword = hasher.HashPassword(phUser, tempPassword);

                var auth = new EmployeeAuths
                {
                    EmployeeId = employee.EmployeeId,
                    Email = dto.Email,
                    PasswordHash = hashedPassword,
                    PasswordStatus = "temporary",
                    AuthProvider = "local",
                    EmployeeRole = dto.EmployeeRole,
                    AccountStatus = "active",
                    CreatedAt = DateTime.UtcNow
                };

                dbContext.EmployeeAuths.Add(auth);
                await dbContext.SaveChangesAsync();

                var newEmployee = employee.EmployeeDisplayId;
                var audit = new AuditLogs
                {
                    EmployeeDisplayId = user,
                    BranchDisplayId = userBranch,
                    LogAction = $"Added account ({newEmployee})",
                    LogModule = "Employee Management",
                    LogTimestamp = DateTime.UtcNow
                };
                dbContext.AuditLogs.Add(audit);
                await dbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                return ServiceResult.Ok(new
                {
                    employee.EmployeeId,
                    employee.EmployeeDisplayId,
                    employee.EmployeeFullName
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(ex.ToString());
            }
        }
    }
}
