using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.RequestDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System.Data;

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

                var fromBranch = await dbContext.Branches
                    .FirstOrDefaultAsync(b => b.branch_id == dto.from_branch);

                if (fromBranch == null)
                    return ServiceResult.Fail("Source branch not found");

                foreach (var item in dto.items)
                {
                    var fromBranchInventory = await dbContext.Inventories
                        .FirstOrDefaultAsync(i =>
                            i.branch_id == dto.from_branch &&
                            i.product_id == item.product_id);

                    if (fromBranchInventory == null)
                    {
                        return ServiceResult.Fail(
                            $"Product ID {item.product_id} is not available in the source branch");
                    }

                    if (fromBranchInventory.product_qty < item.requested_qty)
                    {
                        return ServiceResult.Fail(
                            $"Insufficient quantity for Product ID {item.product_id}");
                    }
                }


                var toBranch = await dbContext.Branches
                    .FirstOrDefaultAsync(b => b.branch_id == dto.to_branch);

                if (toBranch == null)
                    return ServiceResult.Fail("Destination branch not found");

                var request = new Requests
                {
                    from_branch_id = dto.from_branch,
                    to_branch_id = dto.to_branch,

                    employee_id = userId,

                    request_status = "PENDING",

                    request_message = dto.request_message,
                    request_comment = null,

                    from_branch_name = fromBranch.branch_location,
                    to_branch_name = toBranch.branch_location,

                    request_date_submitted = DateTime.UtcNow
                };

                dbContext.Requests.Add(request);
                await dbContext.SaveChangesAsync();

                foreach (var item in dto.items)
                {
                    dbContext.RequestItems.Add(new RequestItems
                    {
                        request_id = request.request_id,

                        product_id = item.product_id,

                        requested_qty = item.requested_qty,
                        received_qty = 0,

                        item_status = "PENDING"
                    });
                }

                var approvals = new List<RequestApprovals>
                {
                    new RequestApprovals
                    {
                        request_id = request.request_id,
                        stage = "MANAGER",
                        approval_order = 1,
                        status = "PENDING"
                    },

                    new RequestApprovals
                    {
                        request_id = request.request_id,
                        stage = "OWNER",
                        approval_order = 2,
                        status = "PENDING"
                    },

                    new RequestApprovals
                    {
                        request_id = request.request_id,
                        stage = "FULFILLING_MANAGER",
                        approval_order = 3,
                        status = "PENDING"
                    }
                };

                if (userRole == "OWNER")
                {
                    var ownerApproval = approvals
                        .First(a => a.stage == "OWNER");

                    ownerApproval.status = "APPROVED";
                    ownerApproval.approver_id = userId;
                    ownerApproval.approved_at = DateTime.UtcNow;
                    ownerApproval.remarks = "Auto-approved by owner";
                }

                else if (userRole == "MANAGER")
                {
                    var fulfillingApproval = approvals
                        .First(a => a.stage == "FULFILLING_MANAGER");

                    fulfillingApproval.status = "APPROVED";
                    fulfillingApproval.approver_id = userId;
                    fulfillingApproval.approved_at = DateTime.UtcNow;
                    fulfillingApproval.remarks = "Auto-approved because requester is manager";
                }

                var nextPending = approvals
                    .Where(a => a.status == "PENDING")
                    .OrderBy(a => a.approval_order)
                    .FirstOrDefault();

                request.request_status = nextPending == null
                    ? "APPROVED"
                    : $"PENDING {nextPending.stage}";

                dbContext.RequestApprovals.AddRange(approvals);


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
                var innerError = ex.InnerException != null ? ex.InnerException.Message : ex.Message;
                return ServiceResult.Fail($"Database Error: {innerError}");
            }
        }  
    }
}