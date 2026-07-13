using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.EmployeeDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace InventorySystemBackend.Services.EmployeeServices
{
    public class EmployeeUpdateAuthService
    {
        private readonly DatabaseContext dbContext;
        private readonly IConfiguration configuration;

        public EmployeeUpdateAuthService(DatabaseContext dbContext, IConfiguration configuration)
        {
            this.dbContext = dbContext;
            this.configuration = configuration;
        }

        public async Task<ServiceResult> UpdateEmployeeAuthAsync(int id, UpdateEmployeeAuthDTO dto, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var user = claims.employeeDisplayId;
                var userBranch = claims.branchDisplayId;

                // FIXED: Only search by employee_id, never by auth_id primary key
                var auth = await dbContext.EmployeeAuths
                    .Include(a => a.Employee)
                    .FirstOrDefaultAsync(x => x.employee_id == id);

                if (auth == null)
                    return ServiceResult.Fail("Account not found in auth table");

                auth.email = dto.email;
                auth.employee_role = dto.employee_role;
                auth.password_status = dto.password_status;

                await dbContext.SaveChangesAsync();

                var audit = new AuditLogs
                {
                    employee_display_id = user,
                    branch_display_id = userBranch,
                    log_action = $"Updated account authentication ({(auth.Employee != null ? auth.Employee.employee_display_id : "Unknown")})",
                    log_module = "Employee Management",
                    log_timestamp = DateTime.UtcNow
                };

                dbContext.AuditLogs.Add(audit);
                await dbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                return ServiceResult.Ok(new
                {
                    auth.email,
                    auth.employee_role,
                    auth.password_status
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(ex.ToString());
            }
        }

        public async Task<ServiceResult> UpdatePasswordAsync(int id, UpdatePasswordDTO dto, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var auth = await dbContext.EmployeeAuths
                    .Include(a => a.Employee)
                    .FirstOrDefaultAsync(x => x.employee_id == id);

                if (auth == null)
                    return ServiceResult.Fail("Account not found");

                var hasher = new PasswordHasher<object>();
                auth.password_hash = hasher.HashPassword(null, dto.new_password);
                auth.password_status = "active";

                var audit = new AuditLogs
                {
                    employee_display_id = claims.employeeDisplayId,
                    branch_display_id = claims.branchDisplayId,
                    log_action = $"Updated custom password for ({auth.Employee.employee_display_id})",
                    log_module = "Employee Management",
                    log_timestamp = DateTime.UtcNow
                };

                dbContext.AuditLogs.Add(audit);
                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return ServiceResult.Ok(new { message = "Password updated successfully" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(ex.ToString());
            }
        }

        public async Task<ServiceResult> ResetPasswordAsync(int id, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var role = claims.role;
                var user = claims.employeeDisplayId;
                var userBranch = claims.branchDisplayId;
                var auth = await dbContext.EmployeeAuths
                    .Include(a => a.Employee)
                    .FirstOrDefaultAsync(x => x.employee_id == id);

                if (auth == null)
                    return ServiceResult.Fail("Account not found");

                // HARDCODED PASSWORD FIX
                // Bypasses appsettings.json to guarantee the correct string is hashed
                var tempPassword = "ZFranco123!";

                var hasher = new PasswordHasher<object>();
                var hashedPassword = hasher.HashPassword(null, tempPassword);
                auth.password_hash = hashedPassword;

                auth.password_status = "temporary";
                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                var audit = new AuditLogs
                {
                    employee_display_id = user,
                    branch_display_id = userBranch,
                    log_action = $"Reset password for ({auth.Employee.employee_display_id})",
                    log_module = "Employee Management",
                    log_timestamp = DateTime.UtcNow
                };

                dbContext.AuditLogs.Add(audit);
                await dbContext.SaveChangesAsync();

                return ServiceResult.Ok(new { message = "Password reset successfully", tempPassword });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(ex.ToString());
            }
        }

        public async Task<ServiceResult> DeactivateAccount(int id, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var role = claims.role;
                var user = claims.employeeDisplayId;
                var userBranch = claims.branchDisplayId;
                var auth = await dbContext.EmployeeAuths
                    .Include(a => a.Employee)
                    .FirstOrDefaultAsync(x => x.employee_id == id);

                if (auth == null)
                    return ServiceResult.Fail("Auth record not found");

                auth.account_status = "deactivated";
                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                var audit = new AuditLogs
                {
                    employee_display_id = user,
                    branch_display_id = userBranch,
                    log_action = $"Deactivated account ({auth.Employee.employee_display_id})",
                    log_module = "Employee Management",
                    log_timestamp = DateTime.UtcNow
                };

                dbContext.AuditLogs.Add(audit);
                await dbContext.SaveChangesAsync();

                return ServiceResult.Ok(new { message = "Account deactivated successfully" });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(ex.ToString());
            }
        }
    }
}