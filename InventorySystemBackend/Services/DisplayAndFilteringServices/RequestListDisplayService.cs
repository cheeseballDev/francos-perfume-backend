using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.DeliveryDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.DTOs.RequestDTOs;
using InventorySystemBackend.Models.Entities;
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

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                query = query.Where(r =>
                    EF.Functions.Like(r.request_display_id, $"%{filter.Search}%") ||
                    EF.Functions.Like(r.request_status, $"%{filter.Search}%") ||
                    r.RequestItems.Any(ri => EF.Functions.Like(ri.Product.product_name, $"%{filter.Search}%") ||
                    EF.Functions.Like(r.request_message, $"%{filter.Search}%")));
            }

            if (filter.FromDate.HasValue)
            {
                query = query.Where(r =>
                    r.request_date_submitted >= filter.FromDate.Value);
            }

            if (filter.ToDate.HasValue)
            {
                query = query.Where(r =>
                    r.request_date_submitted <= filter.ToDate.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.Status))
            {
                query = query.Where(r =>
                    r.request_status == filter.Status);
            }

            if (!string.IsNullOrWhiteSpace(filter.Direction))
            {
                if (filter.Direction == "INBOUND")
                {
                    query = query.Where(r => r.to_branch_id == Convert.ToInt32(claims.branchId));
                }
                else if (filter.Direction == "OUTBOUND")
                {
                    query = query.Where(r => r.from_branch_id == Convert.ToInt32(claims.branchId));
                }
            }

            var totalRequests = await query.CountAsync();

            var totalPages = (int)Math.Ceiling(
                totalRequests / (double)filter.PageSize);

            var data = await query
                .OrderByDescending(r => r.request_date_submitted)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(r => new DisplayRequestDTO
                {
                    RequestId = r.request_id,
                    RequestDisplayId = r.request_display_id,
                    FromBranchId = r.from_branch_id,
                    ToBranchId = r.to_branch_id,
                    RequestedFrom = r.FromBranch != null ? r.FromBranch.branch_location : "Unknown",
                    DeliveredTo = r.ToBranch != null ? r.ToBranch.branch_location : "Unknown",
                    EmployeeDisplayId = r.Employee != null ? r.Employee.employee_display_id : "Unknown",
                    RequestStatus = r.request_status,
                    RequestStage = r.RequestApprovals.Any(a => a.status == "PENDING")
                        ? r.RequestApprovals
                            .Where(a => a.status == "PENDING")
                            .OrderBy(a => a.approval_order)
                            .Select(a => a.stage)
                            .FirstOrDefault()
                        : "APPROVED",
                    RequestMessage = r.request_message,
                    RequestComment = r.request_comment,
                    RequestDateSubmitted = r.request_date_submitted,
                    ItemCount = r.RequestItems.Count
                })
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                totalRequests,
                totalPages,
                filter.Page,
                filter.PageSize,
                data
            });
        }

        public async Task<ServiceResult> RequestDetails(int id)
        {
            try
            {
                var request = await dbContext.Requests
                    .Include(r => r.FromBranch)
                    .Include(r => r.ToBranch)
                    .Include(r => r.Employee)
                    .Include(r => r.RequestItems)
                        .ThenInclude(ri => ri.Product)
                    .Include(r => r.RequestApprovals)
                        .ThenInclude(a => a.ApproverId)
                    .FirstOrDefaultAsync(r => r.request_id == id);

                if (request == null)
                    return ServiceResult.Fail("Request not found");

                var result = new DisplayRequestDetailsDTO
                {
                    RequestId = request.request_id,
                    RequestDisplayId = request.request_display_id,
                    FromBranchId = request.from_branch_id,
                    ToBranchId = request.to_branch_id,
                    RequestedFrom = request.FromBranch != null ? request.FromBranch.branch_location : "Unknown",
                    DeliveredTo = request.ToBranch != null ? request.ToBranch.branch_location : "Unknown",
                    EmployeeDisplayId = request.Employee != null ? request.Employee.employee_display_id : "Unknown",
                    RequestStatus = request.request_status,
                    RequestMessage = request.request_message,
                    RequestComment = request.request_comment,
                    RequestDateSubmitted = request.request_date_submitted,

                    Items = request.RequestItems
                        .Select(i => new DisplayRequestItemDetailsDTO
                        {
                            RequestItemId = i.request_item_id,
                            ProductDisplayId = i.Product != null ? i.Product.product_display_id : "Unknown",
                            ProductName = i.Product != null ? i.Product.product_name : "Unknown",
                            RequestedQty = i.requested_qty,
                            ReceivedQty = i.received_qty,
                            ItemStatus = i.item_status,
                            Remarks = i.remarks
                        })
                        .ToList(),

                    Approvals = request.RequestApprovals
                        .OrderBy(a => a.approval_order)
                        .Select(a => new DisplayRequestApprovalDetailsDTO
                        {
                            Stage = a.stage,
                            Status = a.status,
                            Remarks = a.remarks,
                            ApprovedAt = a.approved_at,
                            Approver = a.ApproverId != null ? a.ApproverId.employee_display_id : null
                        })
                        .ToList()
                };

                return ServiceResult.Ok(result);
            }
            catch (Exception ex)
            {
                return ServiceResult.Fail($"Error loading request details: {ex.Message}");
            }
        }
    }
}
