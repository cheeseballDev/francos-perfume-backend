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
                    EF.Functions.Like(a.log_display_id, $"%{filter.Search}%") ||
                    EF.Functions.Like(a.employee_display_id, $"%{filter.Search}%") ||
                    EF.Functions.Like(a.log_action, $"%{filter.Search}%"));
            }

            if (!string.IsNullOrWhiteSpace(filter.Module))
            {
                query = query.Where(a => a.log_module == filter.Module);
            }

            if (filter.FromDate.HasValue)
            {
                query = query.Where(a =>
                    a.log_timestamp >= filter.FromDate.Value);
            }

            if (filter.ToDate.HasValue)
            {
                query = query.Where(a =>
                    a.log_timestamp <= filter.ToDate.Value);
            }

            var totalAuditLogs = await query.CountAsync();

            var totalAuditPages = (int)Math.Ceiling(
                totalAuditLogs / (double)filter.PageSize);

            var data = await query
                .OrderByDescending(a => a.log_timestamp)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(a => new AuditLogDisplayDTO
                {
                    LogId = a.log_id,
                    LogDisplayId = a.log_display_id,
                    EmployeeDisplayId = a.employee_display_id,
                    BranchDisplayId = a.branch_display_id,
                    LogAction = a.log_action,
                    LogModule = a.log_module,
                    LogTimestamp = a.log_timestamp
                })
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                totalAuditLogs,
                totalAuditPages,
                filter.Page,
                filter.PageSize,
                data
            });
        }

        public async Task<ServiceResult> AuditLogDetails(int id)
        {
            var auditLog = await dbContext.AuditLogs
                .Where(a => a.log_id == id)
                .Select(a => new AuditLogDisplayDTO
                {
                    LogId = a.log_id,
                    LogDisplayId = a.log_display_id,
                    EmployeeDisplayId = a.employee_display_id,
                    BranchDisplayId = a.branch_display_id,
                    LogAction = a.log_action,
                    LogModule = a.log_module,
                    LogTimestamp = a.log_timestamp
                })
                .FirstOrDefaultAsync();
            if (auditLog == null)
            {
                return ServiceResult.Fail("Audit log not found.");
            }
            return ServiceResult.Ok(auditLog);
        }
    }
}
