using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.EmployeeDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace InventorySystemBackend.Services.EmployeeServices
{
    public class AccountUpdateAuthService
    {
        private readonly DatabaseContext dbContext;
        private readonly IConfiguration configuration;

        public AccountUpdateAuthService(DatabaseContext dbContext, IConfiguration configuration)
        {
            this.dbContext = dbContext;
            this.configuration = configuration;
        }

        public async Task<ServiceResult> UpdateEmployeeAuthAsync(int id, UpdateEmployeeAuthDTO dto, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var user = claims.EmployeeDisplayId;
                var userBranch = claims.BranchLocation;

                var auth = await dbContext.EmployeeAuths
                    .Include(a => a.Employee)
                    .FirstOrDefaultAsync(x => x.EmployeeId == id);

                if (auth == null)
                    return ServiceResult.Fail("Account not found in auth table");

                auth.Email = dto.Email;
                auth.EmployeeRole = dto.EmployeeRole;
                auth.PasswordStatus = dto.PasswordStatus;

                await dbContext.SaveChangesAsync();

                var audit = new AuditLogs
                {
                    EmployeeDisplayId = user,
                    BranchLocation = userBranch,
                    LogAction = $"Updated account authentication ({(auth.Employee != null ? auth.Employee.EmployeeDisplayId : "Unknown")})",
                    LogModule = "Employee Management",
                    LogTimestamp = DateTime.UtcNow
                };

                dbContext.AuditLogs.Add(audit);
                await dbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                return ServiceResult.Ok(new
                {
                    auth.Email,
                    auth.EmployeeRole,
                    auth.PasswordStatus
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(ex.ToString());
            }
        }

        public async Task<ServiceResult> UpdateAccountPasswordAsync(int id, UpdatePasswordDTO dto, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var auth = await dbContext.EmployeeAuths
                    .Include(a => a.Employee)
                    .FirstOrDefaultAsync(x => x.EmployeeId == id);

                if (auth == null)
                    return ServiceResult.Fail("Account not found");

                var hasher = new PasswordHasher<object>();
                var phUser = new object();
                auth.PasswordHash = hasher.HashPassword(phUser, dto.NewPassword);
                auth.PasswordStatus = "active";

                var audit = new AuditLogs
                {
                    EmployeeDisplayId = claims.EmployeeDisplayId,
                    BranchLocation = claims.BranchLocation,
                    LogAction = $"Updated custom password for ({auth.Employee.EmployeeDisplayId})",
                    LogModule = "Employee Management",
                    LogTimestamp = DateTime.UtcNow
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

        public async Task<ServiceResult> ResetAccountPasswordAsync(int id, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var role = claims.Role;
                var user = claims.EmployeeDisplayId;
                var userBranch = claims.BranchLocation;
                var auth = await dbContext.EmployeeAuths
                    .Include(a => a.Employee)
                    .FirstOrDefaultAsync(x => x.EmployeeId == id);

                if (auth == null)
                    return ServiceResult.Fail("Account not found");

                var tempPassword = configuration["DefaultPassword:Password"];
                var hasher = new PasswordHasher<object>();
                var phUser = new object();
                var hashedPassword = hasher.HashPassword(phUser, tempPassword);
                auth.PasswordHash = hashedPassword;

                auth.PasswordStatus = "temporary";
                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                var audit = new AuditLogs
                {
                    EmployeeDisplayId = user,
                    BranchLocation = userBranch,
                    LogAction = $"Reset password for ({auth.Employee.EmployeeDisplayId})",
                    LogModule = "Employee Management",
                    LogTimestamp = DateTime.UtcNow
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

        public async Task<ServiceResult> ToggleAccountStatus(int id, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var role = claims.Role;
                var user = claims.EmployeeDisplayId;
                var userBranch = claims.BranchLocation;
                var auth = await dbContext.EmployeeAuths
                    .Include(a => a.Employee)
                    .FirstOrDefaultAsync(x => x.EmployeeId == id);

                if (auth == null)
                    return ServiceResult.Fail("Auth record not found");

                var logAction = "";
                var message = "";

                if (auth.AccountStatus.ToUpper() == "ACTIVE")
                {
                    auth.AccountStatus = "deactivated";
                    logAction = $"Deactivated account ({auth.Employee.EmployeeDisplayId})";
                    message = "Account deactivated successfully";
                } 
                else if (auth.AccountStatus.ToUpper() == "DEACTIVATED")
                {
                    auth.AccountStatus = "active";
                    logAction = $"Activated account ({auth.Employee.EmployeeDisplayId})";
                    message = "Account reactivated successfully";
                } 
                else
                {
                    return ServiceResult.Fail($"Cannot toggle status for account in state '{auth.AccountStatus}'.");
                }

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                var audit = new AuditLogs
                {
                    EmployeeDisplayId = user,
                    BranchLocation = userBranch,
                    LogAction = logAction,
                    LogModule = "Employee Management",
                    LogTimestamp = DateTime.UtcNow
                };

                dbContext.AuditLogs.Add(audit);
                await dbContext.SaveChangesAsync();

                return ServiceResult.Ok(new { message });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(ex.ToString());
            }
        }
    }
}