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
                .Where(a => a.Status == "PENDING")
                .OrderBy(a => a.ApprovalOrder)
                .FirstOrDefault();

            request.RequestStatus = nextApproval == null
                ? "APPROVED"
                : $"PENDING {nextApproval.Stage}";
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
                    .FirstOrDefaultAsync(r => r.RequestId == requestId);

                if (request == null)
                    return ServiceResult.Fail("Request not found");

                var currentApproval = request.RequestApprovals
                    .Where(a => a.Status == "PENDING")
                    .OrderBy(a => a.ApprovalOrder)
                    .FirstOrDefault();

                if (currentApproval == null)
                    return ServiceResult.Fail("No pending approval");


                if (currentApproval.Stage == "OWNER")
                {
                    if (userRole != "OWNER")
                        return ServiceResult.Fail("Only the owner can approve this stage");
                }
                else if (currentApproval.stage == "SOURCE BRANCH MANAGER")
                {
                    bool valid =
                        userRole == "MANAGER" &&
                        userBranchId == request.FromBranchId;

                    if (!valid)
                        return ServiceResult.Fail("Only the source branch manager can approve this stage");
                }
                else if (currentApproval.stage == "DESTINATION BRANCH MANAGER")
                {
                    bool valid =
                        userRole == "MANAGER" &&
                        userBranchId == request.ToBranchId;

                    if (!valid)
                        return ServiceResult.Fail("Only the destination branch manager can approve this stage");
                }

                currentApproval.Status = "APPROVED";
                currentApproval.ApproverId = userId;
                currentApproval.ApprovedAt = DateTime.UtcNow;
                currentApproval.Remarks = remarks;

                AdvanceRequestStatus(request);

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    EmployeeDisplayId = claims.employeeDisplayId,
                    BranchDisplayId = claims.branchDisplayId,
                    LogAction = $"Approved Request {request.RequestDisplayId}",
                    LogModule = "Request Approval",
                    LogTimestamp = DateTime.UtcNow
                });

                await dbContext.SaveChangesAsync();

                if (request.RequestStatus == "APPROVED")
                {
                    var existingDelivery = await dbContext.Deliveries
                        .AnyAsync(d => d.RequestId == request.RequestId);

                    if (!existingDelivery)
                    {
                        var ownerBranchId = 1;

                        if (request.FromBranchId != ownerBranchId)
                        {
                            var productIds = request.RequestItems
                                .Select(i => i.ProductId)
                                .ToList();

                            var inventoryCheck = await dbContext.InventoryBatchItems
                                .Where(b =>
                                    productIds.Contains(b.ProductId) &&
                                    b.InventoryBatch.BranchId == request.FromBranchId)
                                .GroupBy(b => b.ProductId)
                                .Select(g => new
                                {
                                    ProductId = g.Key,
                                    TotalQty = g.Sum(x => x.Quantity)
                                })
                                .ToDictionaryAsync(
                                    x => x.ProductId,
                                    x => x.TotalQty);


                            foreach (var item in request.RequestItems)
                            {
                                inventoryCheck.TryGetValue(
                                    item.ProductId,
                                    out var availableQty);

                                if (availableQty < item.RequestedQty)
                                {
                                    return ServiceResult.Fail(
                                        $"Insufficient quantity for Product ID {item.Product.ProductName}");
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
                    .FirstOrDefaultAsync(r => r.RequestId == requestId);

                if (request == null)
                    return ServiceResult.Fail("Request not found");    

                var currentApproval = request.RequestApprovals
                    .Where(a => a.Status == "PENDING")
                    .OrderBy(a => a.ApprovalOrder)
                    .FirstOrDefault();

                if (currentApproval == null)
                    return ServiceResult.Fail("No pending approval");

                if (currentApproval.Stage == "OWNER")
                {
                    if (userRole != "OWNER")
                        return ServiceResult.Fail("Only the owner can reject this stage");
                }
                else if (currentApproval.stage == "SOURCE BRANCH MANAGER")
                {
                    bool valid =
                        userRole == "MANAGER" &&
                        userBranchId == request.FromBranchId;

                    if (!valid)
                        return ServiceResult.Fail("Only the source branch manager can reject this stage");
                }
                else if (currentApproval.stage == "DESTINATION BRANCH MANAGER")
                {
                    bool valid =
                        userRole == "MANAGER" &&
                        userBranchId == request.ToBranchId;

                    if (!valid)
                        return ServiceResult.Fail("Only the destination branch manager can reject this stage");
                }

                currentApproval.Status = "REJECTED";
                currentApproval.ApproverId = userId;
                currentApproval.ApprovedAt = DateTime.UtcNow;
                currentApproval.Remarks = remarks;

                request.RequestStatus = "REJECTED";
                request.RequestComment = remarks;

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    EmployeeDisplayId = claims.employeeDisplayId,
                    BranchDisplayId = claims.branchDisplayId,
                    LogAction = $"Rejected Request {request.RequestDisplayId}",
                    LogModule = "Request Approval",
                    LogTimestamp = DateTime.UtcNow
                });

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();


                return ServiceResult.Ok(new
                {
                    request.RequestDisplayId,
                    request.RequestStatus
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