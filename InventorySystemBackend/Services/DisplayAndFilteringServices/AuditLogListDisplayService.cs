using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.ArchiveDisplayDTOs;
using InventorySystemBackend.DTOs.AuditLogDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.DisplayAndFilteringServices
{
    public class AuditLogListDisplayService
    {
        private readonly DatabaseContext dbContext;

        public AuditLogListDisplayService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }


        public async Task<ServiceResult> DisplayAuditLog(AuditLogFilterDTO filter)
        {
            var query = dbContext.AuditLogs.AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                query = query.Where(a =>
                    EF.Functions.ILike(a.LogDisplayId, $"%{filter.Search}%") ||
                    EF.Functions.ILike(a.EmployeeDisplayId, $"%{filter.Search}%") ||
                    EF.Functions.ILike(a.LogAction, $"%{filter.Search}%"));
            }

            if (!string.IsNullOrWhiteSpace(filter.Module))
            {
                query = query.Where(a => a.LogModule == filter.Module);
            }

            if (filter.FromDate.HasValue)
            {
                var fromDate = DateTime.SpecifyKind(filter.FromDate.Value, DateTimeKind.Utc);

                query = query.Where(a => a.LogTimestamp >= fromDate);
            }

            if (filter.ToDate.HasValue)
            {
                var toDate = DateTime.SpecifyKind(filter.ToDate.Value, DateTimeKind.Utc);

                query = query.Where(a => a.LogTimestamp <= toDate);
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
