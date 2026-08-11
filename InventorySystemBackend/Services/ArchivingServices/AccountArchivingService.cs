using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace InventorySystemBackend.Services.ArchivingServices
{
    public class AccountArchivingService
    {
        private readonly DatabaseContext dbContext;
        public AccountArchivingService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> ArchiveAccount(int id, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var employeeId = Convert.ToInt32(claims.EmployeeId);

                var profile = await dbContext.EmployeeProfiles
                    .FirstOrDefaultAsync(x => x.EmployeeId == id);

                if (profile == null)
                    return ServiceResult.Fail("Archiving user profile not found.");

                var auth = await dbContext.EmployeeAuths
                    .Include(x => x.Employee)
                    .FirstOrDefaultAsync(x => x.EmployeeId == id);

                if (auth == null)
                    return ServiceResult.Fail($"Account with ID {id} not found.");

                if (auth.AccountStatus == "archived")
                    return ServiceResult.Fail("Account is already archived");

                var branch = await dbContext.Branches
                    .FirstOrDefaultAsync(x => x.BranchId == profile.BranchId);
                
                // congratulations, you found the egg of the easters
                var archivedBy = profile.EmployeeDisplayId ?? "Jeffrey Epstein";

                var archive = new ArchivedAccounts
                {
                    EmployeeId = auth.Employee?.EmployeeId ?? 0,
                    EmployeeDisplayId = auth.Employee?.EmployeeDisplayId ?? "N/A",
                    FirstName = auth.Employee?.FirstName ?? null,
                    MiddleName = auth.Employee?.MiddleName ?? null,
                    LastName = auth.Employee?.LastName ?? null,
                    Email = auth.Email ?? null,
                    EmployeeRole = auth.EmployeeRole ?? null,
                    BranchId = branch.BranchId,
                    BranchLocation = branch.BranchLocation ?? "Unknown",
                    ArchivedBy = archivedBy ?? "System",
                    DateArchived = DateTime.UtcNow
                };
                dbContext.ArchivedAccounts.Add(archive);

                auth.AccountStatus = "archived";

                var audit = new AuditLogs
                {
                    EmployeeDisplayId = profile.EmployeeDisplayId,
                    BranchLocation = profile.Branch.BranchLocation,
                    LogAction = $"Archived account ({auth.Employee.EmployeeDisplayId})",
                    LogModule = "Employee Management",
                    LogTimestamp = DateTime.UtcNow
                };
                dbContext.AuditLogs.Add(audit);

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return ServiceResult.Ok(new
                {
                    archive.AccountArchiveId,
                    archive.AccountArchiveDisplayId,
                    auth.EmployeeId,
                    auth.AccountStatus
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(ex.ToString());
            }
        }

        public async Task<ServiceResult> RestoreAccount(int id, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var employeeId = Convert.ToInt32(claims.EmployeeId);

                var profile = await dbContext.EmployeeProfiles
                    .Include(x => x.Branch)
                    .FirstOrDefaultAsync(x => x.EmployeeId == employeeId);

                if (profile == null)
                    return ServiceResult.Fail("Profile not found");

                var auth = await dbContext.EmployeeAuths
                    .Include(x => x.Employee)
                    .FirstOrDefaultAsync(x => x.EmployeeId == id);

                if (auth == null)
                    return ServiceResult.Fail("Auth record not found");

                if (auth.AccountStatus == "active")
                    return ServiceResult.Fail("Account is already active");

                auth.AccountStatus = "active";

                var archivedAccount = await dbContext.ArchivedAccounts
                    .FirstOrDefaultAsync(x => x.EmployeeId == id);

                if (archivedAccount != null)
                {
                    dbContext.ArchivedAccounts.Remove(archivedAccount);
                }

                var audit = new AuditLogs
                {
                    EmployeeDisplayId = profile.EmployeeDisplayId,
                    BranchLocation = profile.Branch.BranchLocation,
                    LogAction = $"Restored account ({auth.Employee.EmployeeDisplayId})",
                    LogModule = "Employee Management",
                    LogTimestamp = DateTime.UtcNow
                };

                dbContext.AuditLogs.Add(audit);

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return ServiceResult.Ok(new
                {
                    auth.EmployeeId,
                    auth.AccountStatus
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
