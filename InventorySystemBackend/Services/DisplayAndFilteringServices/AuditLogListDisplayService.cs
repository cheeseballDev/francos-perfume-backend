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

            if (!string.IsNullOrWhiteSpace(filter.search))
            {
                query = query.Where(a =>
                    EF.Functions.Like(a.log_display_id, $"%{filter.search}%") ||
                    EF.Functions.Like(a.employee_display_id, $"%{filter.search}%") ||
                    EF.Functions.Like(a.log_action, $"%{filter.search}%"));
            }

            if (!string.IsNullOrWhiteSpace(filter.module))
            {
                query = query.Where(a => a.log_module == filter.module);
            }

            if (filter.fromDate.HasValue)
            {
                query = query.Where(a =>
                    a.log_timestamp >= filter.fromDate.Value);
            }

            if (filter.toDate.HasValue)
            {
                query = query.Where(a =>
                    a.log_timestamp <= filter.toDate.Value);
            }

            var totalAuditLogs = await query.CountAsync();

            var totalAuditPages = (int)Math.Ceiling(
                totalAuditLogs / (double)filter.pageSize);

            var data = await query
                .OrderByDescending(a => a.log_timestamp)
                .Skip((filter.page - 1) * filter.pageSize)
                .Take(filter.pageSize)
                .Select(a => new AuditLogDisplayDTO
                {
                    log_id = a.log_id,
                    log_display_id = a.log_display_id,
                    employee_display_id = a.employee_display_id,
                    branch_display_id = a.branch_display_id,
                    log_action = a.log_action,
                    log_module = a.log_module,
                    log_timestamp = a.log_timestamp
                })
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                totalAuditLogs,
                totalAuditPages,
                filter.page,
                filter.pageSize,
                data
            });
        }

        public async Task<ServiceResult> AuditLogDetails(int id)
        {
            var auditLog = await dbContext.AuditLogs
                .Where(a => a.log_id == id)
                .Select(a => new AuditLogDisplayDTO
                {
                    log_id = a.log_id,
                    log_display_id = a.log_display_id,
                    employee_display_id = a.employee_display_id,
                    branch_display_id = a.branch_display_id,
                    log_action = a.log_action,
                    log_module = a.log_module,
                    log_timestamp = a.log_timestamp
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
