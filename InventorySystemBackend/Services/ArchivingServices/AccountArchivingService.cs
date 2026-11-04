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

                var archiver = await dbContext.EmployeeProfiles
                    .Include(x => x.Branch)
                    .FirstOrDefaultAsync(x => x.EmployeeId == employeeId);

                var profile = await dbContext.EmployeeProfiles
                    .FirstOrDefaultAsync(x => x.EmployeeId == id);

                if (profile == null)
                    return ServiceResult.Fail("Archiving user profile not found.");

                if (archiver == null)
                    return ServiceResult.Fail("Archiving employee profile not found.");

                var auth = await dbContext.EmployeeAuths
                    .Include(x => x.Employee)
                    .FirstOrDefaultAsync(x => x.EmployeeId == id);

                if (auth == null)
                    return ServiceResult.Fail($"Account with ID {id} not found.");

                if (auth.AccountStatus == "ARCHIVED")
                    return ServiceResult.Fail("Account is already archived");

                var branch = await dbContext.Branches
                    .FirstOrDefaultAsync(x => x.BranchId == profile.BranchId);

                if (branch == null)
                    return ServiceResult.Fail("Employee branch not found.");

                // congratulations, you found the egg of the easters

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
                    ArchivedBy = $"{archiver.FirstName} {archiver.LastName}" ?? "Jeffrey Epstein",
                    DateArchived = DateTime.UtcNow
                };
                dbContext.ArchivedAccounts.Add(archive);

                auth.AccountStatus = "ARCHIVED";

                auth.TokenVersion++;

                var audit = new AuditLogs
                {
                    EmployeeDisplayId = archiver.EmployeeDisplayId,
                    EmployeeName = claims.EmployeeName,
                    BranchLocation = branch.BranchLocation,
                    LogAction = $"Archived account ({profile.EmployeeDisplayId})",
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

                var archiver = await dbContext.EmployeeProfiles
                    .Include(x => x.Branch)
                    .FirstOrDefaultAsync(x => x.EmployeeId == employeeId);

                if (archiver == null)
                    return ServiceResult.Fail("Restoring employee profile not found.");

                if (archiver.Branch == null)
                    return ServiceResult.Fail("Restoring employee branch not found.");

                var archivedAccount = await dbContext.ArchivedAccounts
                    .FirstOrDefaultAsync(x => x.AccountArchiveId == id);

                if (archivedAccount == null)
                    return ServiceResult.Fail("Archived account record not found");

                var profile = await dbContext.EmployeeProfiles
                    .Include(x => x.Branch)
                    .FirstOrDefaultAsync(x => x.EmployeeId == archivedAccount.EmployeeId);

                if (profile == null)
                    return ServiceResult.Fail("Profile not found");

                var auth = await dbContext.EmployeeAuths
                    .Include(x => x.Employee)
                    .FirstOrDefaultAsync(x => x.EmployeeId == archivedAccount.EmployeeId);

                if (auth == null)
                    return ServiceResult.Fail("Auth record not found");

                if (auth.AccountStatus == "ACTIVE")
                    return ServiceResult.Fail("Account is already active");

                auth.AccountStatus = "ACTIVE";

                auth.TokenVersion++;

                dbContext.ArchivedAccounts.Remove(archivedAccount);

                var audit = new AuditLogs
                {
                    EmployeeDisplayId = archiver.EmployeeDisplayId,
                    EmployeeName = claims.EmployeeName,
                    BranchLocation = archiver.Branch.BranchLocation,
                    LogAction = $"Restored account ({profile.EmployeeDisplayId})",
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
