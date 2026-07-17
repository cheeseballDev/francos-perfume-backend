using InventorySystemBackend.Data;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services.DeliveryServices;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.RequestServices
{
    public class RequestApprovalService
    {
        private readonly DatabaseContext dbContext;
        private readonly CreateFromRequestService createFromRequestService;

        public RequestApprovalService(
            DatabaseContext dbContext,
            CreateFromRequestService createFromRequestService)
        {
            this.dbContext = dbContext;
            this.createFromRequestService = createFromRequestService;
        }

        private void AdvanceRequestStatus(Requests request)
        {
            var nextApproval = request.RequestApprovals
                .Where(a => a.status == "PENDING")
                .OrderBy(a => a.approval_order)
                .FirstOrDefault();

            request.request_status = nextApproval == null
                ? "APPROVED"
                : $"PENDING {nextApproval.stage}";
        }

        public async Task<ServiceResult> ApproveRequestAsync(int requestId, ClaimsGetter claims, string? remarks = null)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var userId = int.Parse(claims.employeeId);
                var userRole = claims.role.ToUpper();
                var userBranchId = int.Parse(claims.branchId);

                var request = await dbContext.Requests
                    .Include(r => r.RequestApprovals)
                    .Include(r => r.RequestItems)
                    .ThenInclude(i => i.Product)
                    .FirstOrDefaultAsync(r => r.request_id == requestId);

                if (request == null)
                    return ServiceResult.Fail("Request not found");

                var currentApproval = request.RequestApprovals
                    .Where(a => a.status == "PENDING")
                    .OrderBy(a => a.approval_order)
                    .FirstOrDefault();

                if (currentApproval == null)
                    return ServiceResult.Fail("No pending approval");


                if (currentApproval.stage == "OWNER")
                {
                    if (userRole != "OWNER")
                        return ServiceResult.Fail("Only the owner can approve this stage");
                }
                else if (currentApproval.stage == "SOURCE BRANCH MANAGER")
                {
                    bool valid =
                        userRole == "MANAGER" &&
                        userBranchId == request.from_branch_id;

                    if (!valid)
                        return ServiceResult.Fail("Only the source branch manager can approve this stage");
                }
                else if (currentApproval.stage == "DESTINATION BRANCH MANAGER")
                {
                    bool valid =
                        userRole == "MANAGER" &&
                        userBranchId == request.to_branch_id;

                    if (!valid)
                        return ServiceResult.Fail("Only the destination branch manager can approve this stage");
                }

                currentApproval.status = "APPROVED";
                currentApproval.approver_id = userId;
                currentApproval.approved_at = DateTime.UtcNow;
                currentApproval.remarks = remarks;

                AdvanceRequestStatus(request);

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    employee_display_id = claims.employeeDisplayId,
                    branch_display_id = claims.branchDisplayId,
                    log_action = $"Approved Request {request.request_display_id}",
                    log_module = "Request Approval",
                    log_timestamp = DateTime.UtcNow
                });

                await dbContext.SaveChangesAsync();

                if (request.request_status == "APPROVED")
                {
                    var existingDelivery = await dbContext.Deliveries
                        .AnyAsync(d => d.request_id == request.request_id);

                    if (!existingDelivery)
                    {
                        var ownerBranchId = 1;

                        if (request.from_branch_id != ownerBranchId)
                        {
                            var productIds = request.RequestItems
                                .Select(i => i.product_id)
                                .ToList();

                            var inventoryCheck = await dbContext.InventoryBatchItems
                                .Where(b =>
                                    productIds.Contains(b.product_id) &&
                                    b.InventoryBatch.branch_id == request.from_branch_id)
                                .GroupBy(b => b.product_id)
                                .Select(g => new
                                {
                                    ProductId = g.Key,
                                    TotalQty = g.Sum(x => x.quantity)
                                })
                                .ToDictionaryAsync(
                                    x => x.ProductId,
                                    x => x.TotalQty);


                            foreach (var item in request.RequestItems)
                            {
                                inventoryCheck.TryGetValue(
                                    item.product_id,
                                    out var availableQty);

                                if (availableQty < item.requested_qty)
                                {
                                    return ServiceResult.Fail(
                                        $"Insufficient quantity for Product ID {item.Product.product_name}");
                                }
                            }
                        }

                        var deliveryResult = await createFromRequestService.CreateFromRequestAsync(request.request_id, claims);


                        if (!deliveryResult.Success)
                        {
                            return deliveryResult;
                        }
                    }
                }

                await transaction.CommitAsync();

                return ServiceResult.Ok(new
                {
                    request.request_display_id,
                    request.request_status,
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                return ServiceResult.Fail(
                    $"EXCEPTION: {ex}\n\nINNER: {ex.InnerException?.Message}"
                );
            }
        }


        public async Task<ServiceResult> RejectRequestAsync(int requestId, ClaimsGetter claims, string remarks)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var userId = int.Parse(claims.employeeId);
                var userRole = claims.role.ToUpper();
                var userBranchId = int.Parse(claims.branchId);

                var request = await dbContext.Requests
                    .Include(r => r.RequestApprovals)
                    .FirstOrDefaultAsync(r => r.request_id == requestId);

                if (request == null)
                    return ServiceResult.Fail("Request not found");    

                var currentApproval = request.RequestApprovals
                    .Where(a => a.status == "PENDING")
                    .OrderBy(a => a.approval_order)
                    .FirstOrDefault();

                if (currentApproval == null)
                    return ServiceResult.Fail("No pending approval");

                if (currentApproval.stage == "OWNER")
                {
                    if (userRole != "OWNER")
                        return ServiceResult.Fail("Only the owner can reject this stage");
                }
                else if (currentApproval.stage == "SOURCE BRANCH MANAGER")
                {
                    bool valid =
                        userRole == "MANAGER" &&
                        userBranchId == request.from_branch_id;

                    if (!valid)
                        return ServiceResult.Fail("Only the source branch manager can reject this stage");
                }
                else if (currentApproval.stage == "DESTINATION BRANCH MANAGER")
                {
                    bool valid =
                        userRole == "MANAGER" &&
                        userBranchId == request.to_branch_id;

                    if (!valid)
                        return ServiceResult.Fail("Only the destination branch manager can reject this stage");
                }

                currentApproval.status = "REJECTED";
                currentApproval.approver_id = userId;
                currentApproval.approved_at = DateTime.UtcNow;
                currentApproval.remarks = remarks;

                request.request_status = "REJECTED";
                request.request_comment = remarks;

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    employee_display_id = claims.employeeDisplayId,
                    branch_display_id = claims.branchDisplayId,
                    log_action = $"Rejected Request {request.request_display_id}",
                    log_module = "Request Approval",
                    log_timestamp = DateTime.UtcNow
                });

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();


                return ServiceResult.Ok(new
                {
                    request.request_display_id,
                    request.request_status
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(ex.Message);
            }
        }
    }
}