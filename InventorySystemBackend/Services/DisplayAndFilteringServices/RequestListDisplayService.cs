using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.DeliveryDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.DTOs.RequestDTOs;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.DisplayAndFilteringServices
{
    public class RequestListDisplayService
    {
        private readonly DatabaseContext dbContext;

        public RequestListDisplayService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> DisplayRequests(RequestFilterDTO filter, ClaimsGetter claims)
        {
            var query = dbContext.Requests
                .Include(r => r.FromBranch)
                .Include(r => r.ToBranch)
                .Include(r => r.Employee)
                .Include(r => r.RequestItems)
                .AsQueryable();

            if (claims.role != "OWNER")
            {
                query = query.Where(r =>
                    r.from_branch_id == Convert.ToInt32(claims.branchId) ||
                    r.to_branch_id == Convert.ToInt32(claims.branchId));
            }

            if (!string.IsNullOrWhiteSpace(filter.search))
            {
                query = query.Where(r =>
                    EF.Functions.Like(r.request_display_id, $"%{filter.search}%") ||
                    EF.Functions.Like(r.request_status, $"%{filter.search}%") ||
                    r.RequestItems.Any(ri => EF.Functions.Like(ri.Product.product_name, $"%{filter.search}%") ||
                    EF.Functions.Like(r.request_message, $"%{filter.search}%")));
            }

            if (filter.fromDate.HasValue)
            {
                query = query.Where(r =>
                    r.request_date_submitted >= filter.fromDate.Value);
            }

            if (filter.toDate.HasValue)
            {
                query = query.Where(r =>
                    r.request_date_submitted <= filter.toDate.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.status))
            {
                query = query.Where(r =>
                    r.request_status == filter.status);
            }

            if (!string.IsNullOrWhiteSpace(filter.direction))
            {
                if (filter.direction == "INBOUND")
                {
                    query = query.Where(r => r.to_branch_id == Convert.ToInt32(claims.branchId));
                }
                else if (filter.direction == "OUTBOUND")
                {
                    query = query.Where(r => r.from_branch_id == Convert.ToInt32(claims.branchId));
                }
            }

            var totalRequests = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(
                totalRequests / (double)filter.pageSize);
            var data = await query
                .OrderByDescending(r => r.request_date_submitted)
                .Skip((filter.page - 1) * filter.pageSize)
                .Take(filter.pageSize)
                .Select(r => new DisplayRequestDTO
                {
                    request_id = r.request_id,
                    request_display_id = r.request_display_id,
                    from_branch_id = r.from_branch_id,
                    to_branch_id = r.to_branch_id,
                    requested_from = r.FromBranch != null ? r.FromBranch.branch_location : "Unknown",
                    delivered_to = r.ToBranch != null ? r.ToBranch.branch_location : "Unknown",
                    employee_display_id = r.Employee != null ? r.Employee.employee_display_id : "Unknown",
                    request_status = r.request_status,
                    request_message = r.request_message,
                    request_comment = r.request_comment,
                    request_date_submitted = r.request_date_submitted,
                    item_count = r.RequestItems.Count
                })
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                totalRequests,
                totalPages,
                filter.page,
                filter.pageSize,
                data
            });
        }
    }
}
