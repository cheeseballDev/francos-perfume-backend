using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.RequestDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.RequestServices
{
    public class CreateRequestService
    {
        private readonly DatabaseContext dbContext;
        private readonly NotificationService notificationService;

        public CreateRequestService(DatabaseContext dbContext, NotificationService notificationService)
        {
            this.dbContext = dbContext;
            this.notificationService = notificationService;
        }

        public async Task<ServiceResult> CreateRequestAsync(
            CreateRequestDTO dto,
            ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var userId = int.Parse(claims.EmployeeId);
                var userBranchId = int.Parse(claims.BranchId);
                var userRole = claims.Role.ToUpper();
                var ownerBranchId = 1;

                var fromBranchId = await dbContext.Branches
                    .Where(b => b.BranchLocation == dto.FromBranch)
                    .Select(b => b.BranchId)
                    .FirstOrDefaultAsync();

                var toBranchId = await dbContext.Branches
                    .Where(b => b.BranchLocation == dto.ToBranch)
                    .Select(b => b.BranchId)
                    .FirstOrDefaultAsync();

                var branches = await dbContext.Branches
                    .Where(b => b.BranchId == fromBranchId || b.BranchId == toBranchId)
                    .ToListAsync();

                var product = await dbContext.Products
                    .Where(p => dto.Items.Select(i => i.ProductId).Contains(p.ProductId))
                    .ToListAsync();

                Branches? fromBranch = branches.FirstOrDefault(b => b.BranchId == fromBranchId);
                if (fromBranch == null)
                    return ServiceResult.Fail("Source branch not found");

                Branches? toBranch = branches.FirstOrDefault(b => b.BranchId == toBranchId);
                if (toBranch == null)
                    return ServiceResult.Fail("Destination branch not found");

                if (fromBranchId == toBranchId)
                    return ServiceResult.Fail("Source and destination branches cannot be the same");

                if(toBranchId == ownerBranchId)
                    return ServiceResult.Fail("Destination branch cannot be the warehouse");

                if (toBranchId != userBranchId && fromBranchId != userBranchId)
                    return ServiceResult.Fail("Cannot create a request that does not involve your branch");

                foreach(var prod in product)
                {
                    if (prod.ProductStatus == "ARCHIVED")
                        return ServiceResult.Fail($"Product {prod.ProductDisplayId} is archived and cannot be requested");
                }

                var productIds = dto.Items.Select(i => i.ProductId).ToList();

                if(fromBranchId != ownerBranchId)
                {
                    var inventoryTotals = await dbContext.InventoryBatchItems
                    .Where(b =>
                        productIds.Contains(b.ProductId) &&
                        b.InventoryBatch.BranchId == fromBranchId)
                    .GroupBy(b => b.ProductId)
                    .Select(g => new
                    {
                        ProductId = g.Key,
                        TotalQty = g.Sum(x => x.Quantity)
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
                }

                var request = new Requests
                {
                    FromBranchId = fromBranchId,
                    ToBranchId = toBranchId,
                    RequestorEmployeeId = userId,
                    RequestStatus = "PENDING",
                    RequestMessage = dto.RequestMessage,
                    RequestComment = null,
                    FromBranchName = fromBranch.BranchLocation,
                    ToBranchName = toBranch.BranchLocation,
                    RequestDateSubmitted = DateTime.UtcNow
                };

                dbContext.Requests.Add(request);
                await dbContext.SaveChangesAsync();

                var requestItems = dto.Items.Select(item => new RequestItems
                {
                    RequestId = request.RequestId,
                    ProductId = item.ProductId,
                    RequestedQty = item.RequestedQty,
                    ReceivedQty = 0,
                    ItemStatus = "PENDING"
                }).ToList();

                dbContext.RequestItems.AddRange(requestItems);

                var approvals = new List<RequestApprovals>();
                int order = 1;

                bool creatorIsOwner = userRole == "OWNER";
                var creatorIsManager = userRole == "MANAGER";

                var sourceApproval = new RequestApprovals
                {
                    RequestId = request.RequestId,
                    Stage = "SOURCE BRANCH MANAGER",
                    ApprovalOrder = order++,
                    Status = "PENDING",
                    RequesterEmployeeId = userId,
                    FromBranchId = fromBranchId,
                    ToBranchId = toBranchId,
                    ApproverName = null
                };

                if (fromBranchId == ownerBranchId)
                {
                    sourceApproval.Status = "BYPASSED";
                    sourceApproval.ApproverId = creatorIsOwner ? userId : null;
                    sourceApproval.ApprovedAt = DateTime.UtcNow;
                    sourceApproval.Remarks = "Bypassed, source branch is the warehouse.";
                    sourceApproval.FromBranchId = fromBranchId;
                    sourceApproval.ToBranchId = toBranchId;
                    sourceApproval.ApproverName = creatorIsOwner ? claims.EmployeeName : null;
                }
                else if (creatorIsManager && fromBranchId == int.Parse(claims.BranchId))
                {
                    sourceApproval.Status = "BYPASSED";
                    sourceApproval.ApproverId = userId;
                    sourceApproval.ApprovedAt = DateTime.UtcNow;
                    sourceApproval.Remarks = "Bypassed, requester is the source branch manager.";
                    sourceApproval.FromBranchId = fromBranchId;
                    sourceApproval.ToBranchId = toBranchId;
                    sourceApproval.ApproverName = claims.EmployeeName;
                }

                approvals.Add(sourceApproval);

                var destinationApproval = new RequestApprovals
                {
                    RequestId = request.RequestId,
                    Stage = "DESTINATION BRANCH MANAGER",
                    ApprovalOrder = order++,
                    Status = "PENDING",
                    RequesterEmployeeId = userId,
                    FromBranchId = fromBranchId,
                    ToBranchId = toBranchId,
                    ApproverName = null
                };

                if (creatorIsManager && toBranchId == int.Parse(claims.BranchId))
                {
                    destinationApproval.Status = "BYPASSED";
                    destinationApproval.ApproverId = userId;
                    destinationApproval.ApprovedAt = DateTime.UtcNow;
                    destinationApproval.Remarks = "Bypassed, requester is the destination branch manager.";
                    destinationApproval.FromBranchId = fromBranchId;
                    destinationApproval.ToBranchId = toBranchId;
                    destinationApproval.ApproverName = claims.EmployeeName;
                }

                approvals.Add(destinationApproval);

                var ownerApproval = new RequestApprovals
                {
                    RequestId = request.RequestId,
                    Stage = "OWNER",
                    ApprovalOrder = order++,
                    Status = "PENDING",
                    RequesterEmployeeId = userId,
                    FromBranchId = fromBranchId,
                    ToBranchId = toBranchId,
                    ApproverName = null
                };

                if (creatorIsOwner)
                {
                    ownerApproval.Status = "BYPASSED";
                    ownerApproval.ApproverId = userId;
                    ownerApproval.ApprovedAt = DateTime.UtcNow;
                    ownerApproval.Remarks = "Bypassed, request created by owner.";
                    ownerApproval.FromBranchId = fromBranchId;
                    ownerApproval.ToBranchId = toBranchId;
                    ownerApproval.ApproverName = claims.EmployeeName;
                }

                approvals.Add(ownerApproval);

                dbContext.RequestApprovals.AddRange(approvals);

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    EmployeeDisplayId = claims.EmployeeDisplayId ?? string.Empty,
                    EmployeeName = claims.EmployeeName ?? string.Empty,
                    BranchLocation = claims.BranchLocation ?? string.Empty,
                    LogAction = $"Created request ({request.RequestDisplayId})",
                    LogModule = "Request Management",
                    LogTimestamp = DateTime.UtcNow
                });

                if (sourceApproval.Status == "PENDING")
                {
                    await notificationService.NotifyBranch(
                        fromBranchId,
                        "New Transfer Request",
                        $"Transfer request {request.RequestDisplayId} requires source branch approval.",
                        "REQUEST",
                        request.RequestId.ToString()
                    );
                }
                else if (destinationApproval.Status == "PENDING")
                {
                    await notificationService.NotifyBranch(
                        toBranchId,
                        "New Transfer Request",
                        $"Transfer request {request.RequestDisplayId} requires destination branch approval.",
                        "REQUEST",
                        request.RequestId.ToString()
                    );
                }
                else if (ownerApproval.Status == "PENDING")
                {
                    await notificationService.NotifyBranch(
                        ownerBranchId,
                        "New Transfer Request",
                        $"Transfer request {request.RequestDisplayId} requires owner approval.",
                        "REQUEST",
                        request.RequestId.ToString()
                    );
                }


                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return ServiceResult.Ok(new
                {
                    request.RequestId,
                    request.RequestDisplayId,
                    request.RequestStatus,
                    request.RequestorEmployeeId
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