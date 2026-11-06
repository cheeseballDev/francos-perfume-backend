using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.RequestDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services.DeliveryServices;
using Microsoft.EntityFrameworkCore;
using Org.BouncyCastle.Asn1.Ocsp;

namespace InventorySystemBackend.Services.RequestServices
{
    public class RequestApprovalService
    {
        private readonly DatabaseContext dbContext;
        private readonly CreateFromRequestService createFromRequestService;
        private readonly NotificationService notificationService;   

        public RequestApprovalService(
            DatabaseContext dbContext,
            CreateFromRequestService createFromRequestService,
            NotificationService notificationService)
        {
            this.dbContext = dbContext;
            this.createFromRequestService = createFromRequestService;
            this.notificationService = notificationService;
        }

        private void AdvanceRequestStatus(Requests request)
        {
            var nextApproval = request.RequestApprovals
                .Where(a => a.Status == "PENDING")
                .OrderBy(a => a.ApprovalOrder)
                .FirstOrDefault();

            if (nextApproval != null)
            {
                request.RequestStatus = $"PENDING {nextApproval.Stage}";
                return;
            }

            var hasActiveItems = request.RequestItems
                .Any(i =>
                    i.ItemStatus != "REJECTED" &&
                    i.ItemStatus != "CANCELLED" &&
                    i.RequestedQty > 0);

            request.RequestStatus = hasActiveItems ? "APPROVED" : "REJECTED";
        }


        public async Task<ServiceResult> ApproveRequestAsync(int requestId, ClaimsGetter claims, List<ApproveRequestDTO> itemApprovals)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var userId = int.Parse(claims.EmployeeId);
                var userRole = claims.Role.ToUpper();
                var userBranchId = int.Parse(claims.BranchId);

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

                if (currentApproval.Stage == "DISPATCH")
                    return ServiceResult.Fail("This request is already pending for dispatch");

                if (currentApproval.Stage == "TRANSIT")
                    return ServiceResult.Fail("This request is already in transit");

                if (currentApproval.Stage == "OWNER")
                {
                    if (userRole != "OWNER")
                        return ServiceResult.Fail("Only the owner can approve this stage");
                }
                else if (currentApproval.Stage == "SOURCE BRANCH MANAGER")
                {
                    var valid =
                        userRole == "MANAGER" &&
                        userBranchId == request.FromBranchId;

                    if (!valid)
                        return ServiceResult.Fail("Only the source branch manager can approve this stage");
                }
                else if (currentApproval.Stage == "DESTINATION BRANCH MANAGER")
                {
                    var valid = userRole == "MANAGER" && userBranchId == request.ToBranchId;

                    if (!valid)
                        return ServiceResult.Fail("Only the destination branch manager can approve this stage");
                }

                if (itemApprovals == null || !itemApprovals.Any())
                    return ServiceResult.Fail("At least one request item is required");

                foreach (var dto in itemApprovals)
                {
                    if (dto.RequestedItemQty is null || dto.RequestedItemQty <= 0)
                    {
                        dto.IsApproved = false;
                        dto.RequestedItemQty = 0;
                    }
                }

                static bool IsActive(RequestItems i) => i.ItemStatus == "PENDING" || i.ItemStatus == "APPROVED";

                foreach (var dto in itemApprovals)
                {
                    var item = request.RequestItems.FirstOrDefault(i => i.RequestItemId == dto.RequestedItemId);
                    if (item == null)
                        return ServiceResult.Fail($"Item {dto.RequestedItemId} does not belong to this request");

                    if (!IsActive(item))
                        continue;

                    if (dto.IsApproved && (dto.RequestedItemQty is null || dto.RequestedItemQty <= 0 || dto.RequestedItemQty > item.RequestedQty))
                        return ServiceResult.Fail($"Approved quantity for {item.Product?.ProductName} must be between 1 and {item.RequestedQty}");
                }

                var missing = request.RequestItems.Where(i => IsActive(i) && !itemApprovals.Any(a => a.RequestedItemId == i.RequestItemId));
                if (missing.Any())
                    return ServiceResult.Fail("Every item must be approved or rejected");

                if (request.FromBranchId != 1)
                {
                    var approvedDtos = itemApprovals
                        .Where(a => a.IsApproved && a.RequestedItemQty.HasValue && a.RequestedItemQty.Value > 0)
                        .Where(a => request.RequestItems.Any(i => i.RequestItemId == a.RequestedItemId && IsActive(i)))
                        .ToList();

                    if (approvedDtos.Any())
                    {
                        var productIds = approvedDtos
                            .Select(a => request.RequestItems.First(i => i.RequestItemId == a.RequestedItemId).ProductId)
                            .Distinct()
                            .ToList();

                        var inventoryTotals = await dbContext.InventoryBatchItems
                            .Where(b => productIds.Contains(b.ProductId) && b.InventoryBatch.BranchId == request.FromBranchId)
                            .GroupBy(b => b.ProductId)
                            .Select(g => new { ProductId = g.Key, TotalQty = g.Sum(x => x.Quantity) })
                            .ToDictionaryAsync(x => x.ProductId, x => x.TotalQty);

                        foreach (var dto in approvedDtos)
                        {
                            var item = request.RequestItems.First(i => i.RequestItemId == dto.RequestedItemId);
                            inventoryTotals.TryGetValue(item.ProductId, out var availableQty);
                            if (availableQty < dto.RequestedItemQty!.Value)
                                return ServiceResult.Fail($"Insufficient inventory for Product {item.Product?.ProductName}. Available: {availableQty}, Requested: {dto.RequestedItemQty.Value}");
                        }
                    }
                }

                foreach (var dto in itemApprovals)
                {
                    var item = request.RequestItems.First(i => i.RequestItemId == dto.RequestedItemId);
                    if (!IsActive(item))
                        continue;

                    item.Remarks = dto.Remarks;

                    if (!dto.IsApproved)
                    {
                        item.RequestedQty = 0;
                        item.ItemStatus = "REJECTED";
                    }
                    else
                    {
                        item.RequestedQty = dto.RequestedItemQty!.Value;
                        item.ItemStatus = "APPROVED";
                    }
                }

                if (!request.RequestItems.Any(i => IsActive(i) && i.RequestedQty > 0))
                {
                    currentApproval.Status = "REJECTED";
                    currentApproval.ApproverId = userId;
                    currentApproval.ApprovedAt = DateTime.UtcNow;
                    currentApproval.ApproverName = claims.EmployeeName;
                    currentApproval.Remarks = "All items rejected";

                    foreach (var a in request.RequestApprovals.Where(a => a.Status == "PENDING" && a.ApprovalId != currentApproval.ApprovalId))
                        a.Status = "FINISHED";

                    request.RequestStatus = "REJECTED";

                    await notificationService.NotifyEmployee(
                        request.RequestorEmployeeId,
                        request.ToBranchId,
                        "Request Rejected",
                        $"Request {request.RequestDisplayId} was rejected because no items were approved.",
                        "REQUEST",
                        request.RequestId.ToString());

                    dbContext.AuditLogs.Add(new AuditLogs
                    {
                        EmployeeDisplayId = claims.EmployeeDisplayId,
                        EmployeeName = claims.EmployeeName,
                        BranchLocation = claims.BranchLocation,
                        LogAction = $"Rejected Request {request.RequestDisplayId} (no items approved)",
                        LogModule = "Request Approval",
                        LogTimestamp = DateTime.UtcNow
                    });

                    await dbContext.SaveChangesAsync();
                    await transaction.CommitAsync();

                    return ServiceResult.Ok(new { request.RequestDisplayId, request.RequestStatus });
                }

                currentApproval.Status = "APPROVED";
                currentApproval.ApproverId = userId;
                currentApproval.ApprovedAt = DateTime.UtcNow;
                currentApproval.Remarks = "Request approved";
                currentApproval.ApproverName = claims.EmployeeName;

                var requesterId = currentApproval.RequesterEmployeeId;
                var fromBranchId = request.FromBranchId;
                var toBranchId = request.ToBranchId;

                var nextApproval = request.RequestApprovals
                    .Where(a =>
                        a.Status == "PENDING" &&
                        a.ApprovalId != currentApproval.ApprovalId)
                    .OrderBy(a => a.ApprovalOrder)
                    .FirstOrDefault();

                if (nextApproval != null)
                {
                    var ownerId = await dbContext.EmployeeProfiles
                        .Where(e => e.EmployeeAuths.EmployeeRole == "OWNER")
                        .Select(e => e.EmployeeId)
                        .FirstOrDefaultAsync();

                    var ownerBranchId = await dbContext.EmployeeProfiles
                        .Where(e => e.EmployeeAuths.EmployeeRole == "OWNER")
                        .Select(e => e.BranchId)
                        .FirstOrDefaultAsync();


                    switch (nextApproval.Stage)
                    {
                        case "SOURCE BRANCH MANAGER":
                            await notificationService.NotifyBranch(
                                request.FromBranchId,
                                "Request Approval Required",
                                $"Request {request.RequestDisplayId} needs source branch manager approval.",
                                "REQUEST",
                                request.RequestId.ToString()
                            );
                            if(request.FromBranchId == ownerBranchId)
                            {
                                await notificationService.NotifyEmployee(
                                    ownerId,
                                    ownerBranchId,
                                    "Request Approval Required",
                                    $"Request {request.RequestDisplayId} needs source branch manager approval.",
                                    "REQUEST",
                                    request.RequestId.ToString()
                                );
                            }
                            break;

                        case "DESTINATION BRANCH MANAGER":
                            await notificationService.NotifyBranch(
                                request.ToBranchId,
                                "Request Approval Required",
                                $"Request {request.RequestDisplayId} needs destination branch manager approval.",
                                "REQUEST",
                                request.RequestId.ToString()
                            );
                            break;

                        case "OWNER":
                            await notificationService.NotifyEmployee(
                                ownerId,
                                ownerBranchId,
                                "Request Approval Required",
                                $"Request {request.RequestDisplayId} needs owner approval.",
                                "REQUEST",
                                request.RequestId.ToString()
                            );
                            break;


                    }
                    AdvanceRequestStatus(request);
                }

                else
                {
                    await notificationService.NotifyEmployee(
                        request.RequestorEmployeeId,
                        request.ToBranchId,
                        "Request Approved",
                        $"Request {request.RequestDisplayId} has been approved and is awaiting dispatch.",
                        "REQUEST",
                        request.RequestId.ToString()
                    );

                    await dbContext.SaveChangesAsync();

                    var existingDelivery = await dbContext.Deliveries
                        .AnyAsync(d => d.RequestId == request.RequestId);

                    if (!existingDelivery)
                    {
                        var deliveryItems = request.RequestItems
                            .Where(i =>
                                i.ItemStatus != "REJECTED" &&
                                i.ItemStatus != "CANCELLED" &&
                                i.RequestedQty > 0)
                            .ToList();

                        if (!deliveryItems.Any())
                        {
                            request.RequestStatus = "REJECTED";
                        }
                        else
                        {
                            var deliveryResult = await createFromRequestService.CreateFromRequestAsync(request.RequestId, claims);

                            if (!deliveryResult.Success)
                                return deliveryResult;

                            var deliveryData = deliveryResult.Data as CreateDeliveryResultDTO;

                            if (deliveryData == null)
                                return ServiceResult.Fail("Invalid delivery creation result");

                            dbContext.RequestApprovals.Add(new RequestApprovals
                            {
                                RequestId = request.RequestId,
                                ApprovalOrder = 4,
                                Stage = "DISPATCH",
                                Status = "PENDING",
                                Remarks = "Pending dispatch",
                                RequesterEmployeeId = requesterId,
                                FromBranchId = fromBranchId,
                                ToBranchId = toBranchId,
                                DeliveryId = deliveryData.DeliveryId,
                                ApproverName = null
                            });

                            request.RequestStatus = "PENDING DISPATCH";
                        }
                    }
                    else
                    {
                        request.RequestStatus = "PENDING DISPATCH";
                    }
                }

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    EmployeeDisplayId = claims.EmployeeDisplayId,
                    EmployeeName = claims.EmployeeName,
                    BranchLocation = claims.BranchLocation,
                    LogAction = $"Approved Request {request.RequestDisplayId}",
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

                return ServiceResult.Fail($"EXCEPTION: {ex}\n\nINNER: {ex.InnerException?.Message}");
            }
        }



        public async Task<ServiceResult> RejectRequestAsync(int requestId, ClaimsGetter claims, string remarks)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var userId = int.Parse(claims.EmployeeId);
                var userRole = claims.Role.ToUpper();
                var userBranchId = int.Parse(claims.BranchId);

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

                if (currentApproval.Stage == "DISPATCH")
                    return ServiceResult.Fail("This request is already pending for dispatch");

                if (currentApproval.Stage == "TRANSIT")
                    return ServiceResult.Fail("This request is already in transit");

                if (currentApproval.Stage == "OWNER")
                {
                    if (userRole != "OWNER")
                        return ServiceResult.Fail("Only the owner can reject this stage");
                }
                else if (currentApproval.Stage == "SOURCE BRANCH MANAGER")
                {
                    bool valid =
                        userRole == "MANAGER" &&
                        userBranchId == request.FromBranchId;

                    if (!valid)
                        return ServiceResult.Fail("Only the source branch manager can reject this stage");
                }
                else if (currentApproval.Stage == "DESTINATION BRANCH MANAGER")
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
                currentApproval.ApproverName = claims.EmployeeName;
                
                foreach (var approval in request.RequestApprovals
                    .Where(a => a.Status == "PENDING"))
                {
                    approval.Status = "FINISHED";
                }

                request.RequestStatus = "REJECTED";
                request.RequestComment = remarks;

                await notificationService.NotifyEmployee(
                        request.RequestorEmployeeId,
                        request.ToBranchId,
                        "Request Rejected",
                        $"Request {request.RequestDisplayId} has been rejected.",
                        "REQUEST",
                        request.RequestId.ToString()
                    );

                await dbContext.SaveChangesAsync();

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    EmployeeDisplayId = claims.EmployeeDisplayId,
                    EmployeeName = claims.EmployeeName,
                    BranchLocation = claims.BranchLocation,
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