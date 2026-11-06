using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.ArchiveDisplayDTOs;
using InventorySystemBackend.DTOs.AuditLogDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace InventorySystemBackend.Services.DisplayAndFilteringServices
{
    public class AuditLogListDisplayService
    {
        private readonly DatabaseContext dbContext;

        public AuditLogListDisplayService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }


        public async Task<ServiceResult> DisplayAuditLog(AuditLogFilterDTO filter, ClaimsGetter claims)
        {
            var query = dbContext.AuditLogs.AsQueryable();

            if (claims.Role.ToUpper() != "OWNER")
            {
                query = query.Where(d => d.BranchLocation == claims.BranchLocation);
            }

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                query = query.Where(a =>
                    EF.Functions.ILike(a.LogDisplayId, $"%{filter.Search}%") ||
                    EF.Functions.ILike(a.EmployeeDisplayId, $"%{filter.Search}%") ||
                    EF.Functions.ILike(a.LogAction, $"%{filter.Search}%"));
            }

            if (filter.Module?.Any() == true)
            {
                query = query.Where(a => filter.Module.Contains(a.LogModule));
            }

            if (filter.FromDate.HasValue)
            {
                var fromDate = FilipinoTime.StartOfDayUtc(filter.FromDate.Value);

                query = query.Where(i => i.LogTimestamp >= fromDate);
            }

            if (filter.ToDate.HasValue)
            {
                var toDate = FilipinoTime.EndOfDayUtc(filter.ToDate.Value);

                query = query.Where(i => i.LogTimestamp <= toDate);
            }

            var totalAuditLogs = await query.CountAsync();

            var totalAuditPages = (int)Math.Ceiling(
                totalAuditLogs / (double)filter.PageSize);

            var data = await query
                .OrderByDescending(a => a.LogTimestamp)
                .Skip((filter.PageCount - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(a => new AuditLogDisplayDTO
                {
                    LogId = a.LogId,
                    LogDisplayId = a.LogDisplayId,
                    EmployeeDisplayId = a.EmployeeDisplayId,
                    EmployeeName = a.EmployeeName,
                    BranchLocation = a.BranchLocation,
                    LogAction = a.LogAction,
                    LogModule = a.LogModule,
                    LogTimestamp = a.LogTimestamp
                })
                .ToListAsync();

            return ServiceResult.Ok(new 
            {
                totalAuditLogs,
                totalAuditPages,
                filter.PageCount,
                filter.PageSize,
                data
            });
        }

        public async Task<ServiceResult> AuditLogDetails(int id)
        {
            var auditLog = await dbContext.AuditLogs
                .Where(a => a.LogId == id)
                .Select(a => new AuditLogDisplayDTO
                {
                    LogId = a.LogId,
                    LogDisplayId = a.LogDisplayId,
                    EmployeeDisplayId = a.EmployeeDisplayId,
                    EmployeeName = a.EmployeeName,
                    BranchLocation = a.BranchLocation,
                    LogAction = a.LogAction,
                    LogModule = a.LogModule,
                    LogTimestamp = a.LogTimestamp
                })
                .FirstOrDefaultAsync();
            if (auditLog == null)
            {
                return ServiceResult.Fail("Audit log not found.");
            }
            return ServiceResult.Ok(auditLog);
        }

        public async Task<ServiceResult> AuditLogFilters()
        {
            var modules = await dbContext.AuditLogs
                .Select(a => a.LogModule)
                .Distinct()
                .ToListAsync();
            return ServiceResult.Ok(modules);
        }
    }
}
