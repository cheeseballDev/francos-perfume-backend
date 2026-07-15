using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.RequestDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.RequestServices
{
    public class CreateRequestService
    {
        private readonly DatabaseContext dbContext;

        public CreateRequestService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> CreateRequestAsync(
            CreateRequestDTO dto,
            ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var userId = int.Parse(claims.employeeId);
                var userRole = claims.role.ToUpper();

                var branches = await dbContext.Branches
                    .Where(b => b.branch_id == dto.FromBranch || b.branch_id == dto.ToBranch)
                    .ToListAsync();

                var fromBranch = branches.FirstOrDefault(b => b.branch_id == dto.FromBranch);
                if (fromBranch == null)
                    return ServiceResult.Fail("Source branch not found");

                var toBranch = branches.FirstOrDefault(b => b.branch_id == dto.ToBranch);
                if (toBranch == null)
                    return ServiceResult.Fail("Destination branch not found");

                var productIds = dto.Items.Select(i => i.ProductId).ToList();

                var inventoryTotals = await dbContext.InventoryBatchItems
                    .Where(b =>
                        productIds.Contains(b.product_id) &&
                        b.InventoryBatch.branch_id == dto.FromBranch)
                    .GroupBy(b => b.product_id)
                    .Select(g => new
                    {
                        ProductId = g.Key,
                        TotalQty = g.Sum(x => x.quantity)
                    })
                    .ToDictionaryAsync(x => x.ProductId, x => x.TotalQty);

                foreach (var item in dto.Items)
                {
                    inventoryTotals.TryGetValue(item.ProductId, out var availableQty);

                    if (availableQty < item.RequestedQty)
                    {
                        return ServiceResult.Fail(
                            $"Insufficient quantity for Product ID {item.ProductId}"
                        );
                    }
                }

                var request = new Requests
                {
                    from_branch_id = dto.FromBranch,
                    to_branch_id = dto.ToBranch,
                    employee_id = userId,
                    request_status = "PENDING",
                    request_message = dto.RequestMessage,
                    request_comment = null,
                    from_branch_name = fromBranch.branch_location,
                    to_branch_name = toBranch.branch_location,
                    request_date_submitted = DateTime.UtcNow
                };

                dbContext.Requests.Add(request);
                await dbContext.SaveChangesAsync();

                var requestItems = dto.Items.Select(item => new RequestItems
                {
                    request_id = request.request_id,
                    product_id = item.ProductId,
                    requested_qty = item.RequestedQty,
                    received_qty = 0,
                    item_status = "PENDING"
                }).ToList();

                dbContext.RequestItems.AddRange(requestItems);

                var approvals = new List<RequestApprovals>
                {
                    new RequestApprovals
                    {
                        request_id = request.request_id,
                        stage = "REQUESTING_MANAGER",
                        approval_order = 1,
                        status = "PENDING"
                    },
                    new RequestApprovals
                    {
                        request_id = request.request_id,
                        stage = "FULFILLING_MANAGER",
                        approval_order = 2,
                        status = "PENDING"
                    },
                    new RequestApprovals
                    {
                        request_id = request.request_id,
                        stage = "OWNER",
                        approval_order = 3,
                        status = "PENDING"
                    }
                };

                if (userRole == "OWNER")
                {
                    var owner = approvals.First(a => a.stage == "OWNER");

                    owner.status = "APPROVED";
                    owner.approver_id = userId;
                    owner.approved_at = DateTime.UtcNow;
                    owner.remarks = "Auto-approved by owner";
                }
                else if (userRole == "MANAGER")
                {
                    var manager = approvals.First(a => a.stage == "REQUESTING_MANAGER");

                    manager.status = "APPROVED";
                    manager.approver_id = userId;
                    manager.approved_at = DateTime.UtcNow;
                    manager.remarks = "Auto-approved because requester is manager";
                }

                dbContext.RequestApprovals.AddRange(approvals);

                var nextPending = approvals
                    .Where(a => a.status == "PENDING")
                    .OrderBy(a => a.approval_order)
                    .FirstOrDefault();

                request.request_status = nextPending == null
                    ? "APPROVED"
                    : $"PENDING {nextPending.stage}";

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    employee_display_id = claims.employeeDisplayId,
                    branch_display_id = claims.branchDisplayId,
                    log_action = $"Created Request ({request.request_display_id})",
                    log_module = "Request",
                    log_timestamp = DateTime.UtcNow
                });

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return ServiceResult.Ok(new
                {
                    request.request_id,
                    request.request_display_id,
                    request.request_status
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                var innerError = ex.InnerException?.Message ?? ex.Message;
                return ServiceResult.Fail($"Database Error: {innerError}");
            }
        }
    }
}