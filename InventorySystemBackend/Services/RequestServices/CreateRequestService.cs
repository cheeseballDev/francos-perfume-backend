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
                    .Where(b => b.BranchId == dto.FromBranch || b.BranchId == dto.ToBranch)
                    .ToListAsync();

                Branches? fromBranch = branches.FirstOrDefault(b => b.BranchId == dto.FromBranch);
                if (fromBranch == null)
                    return ServiceResult.Fail("Source branch not found");

                Branches? toBranch = branches.FirstOrDefault(b => b.BranchId == dto.ToBranch);
                if (toBranch == null)
                    return ServiceResult.Fail("Destination branch not found");

                if(toBranch == fromBranch)
                    return ServiceResult.Fail("Source and destination branches cannot be the same");

                var ownerBranchId = 1;
                if(dto.ToBranch == ownerBranchId)
                {
                    return ServiceResult.Fail("Destination branch cannot be the warehouse");
                }

                var productIds = dto.Items.Select(i => i.ProductId).ToList();

                if(dto.FromBranch != ownerBranchId)
                {
                    var inventoryTotals = await dbContext.InventoryBatchItems
                    .Where(b =>
                        productIds.Contains(b.ProductId) &&
                        b.InventoryBatch.BranchId == dto.FromBranch)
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
                    FromBranchId = dto.FromBranch,
                    ToBranchId = dto.ToBranch,
                    EmployeeId = userId,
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

                bool creatorIsOwner = userRole == "OWNER";
                bool creatorIsManager = userRole == "MANAGER";

                var requestingApproval = new RequestApprovals
                {
                    RequestId = request.RequestId,
                    Stage = "REQUESTING_MANAGER",
                    ApprovalOrder = 1,
                    Status = "PENDING"
                };

                if (creatorIsOwner)
                {
                    requestingApproval.Status = "APPROVED";
                    requestingApproval.ApproverId = userId;
                    requestingApproval.ApprovedAt = DateTime.UtcNow;
                    requestingApproval.Remarks = "Bypassed, owner created the request";
                }
                else if (creatorIsManager)
                {
                    requestingApproval.Status = "APPROVED";
                    requestingApproval.ApproverId = userId;
                    requestingApproval.ApprovedAt = DateTime.UtcNow;
                    requestingApproval.Remarks = "Auto-approved, requester is the requesting manager";
                }

                approvals.Add(requestingApproval);


                var fulfillingApproval = new RequestApprovals
                {
                    RequestId = request.RequestId,
                    Stage = "FULFILLING_MANAGER",
                    ApprovalOrder = 2,
                    Status = "PENDING",
                    Remarks = "Requires fulfilling branch manager approval"
                };

                approvals.Add(fulfillingApproval);


                var ownerApproval = new RequestApprovals
                {
                    RequestId = request.RequestId,
                    Stage = "OWNER",
                    ApprovalOrder = 3,
                    Status = "PENDING"
                };

                if (creatorIsOwner)
                {
                    ownerApproval.Status = "APPROVED";
                    ownerApproval.ApproverId = userId;
                    ownerApproval.ApprovedAt = DateTime.UtcNow;
                    ownerApproval.Remarks = "Auto-approved, request created by owner";
                }

                approvals.Add(ownerApproval);

                dbContext.RequestApprovals.AddRange(approvals);

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    EmployeeDisplayId = claims.employeeDisplayId,
                    BranchDisplayId = claims.branchDisplayId,
                    LogAction = $"Created Request ({request.RequestDisplayId})",
                    LogModule = "Request",
                    LogTimestamp = DateTime.UtcNow
                });

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return ServiceResult.Ok(new
                {
                    request.RequestId,
                    request.RequestDisplayId,
                    request.RequestStatus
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