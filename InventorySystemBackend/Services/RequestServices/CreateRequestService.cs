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
                var userBranchId = int.Parse(claims.branchId);
                var userRole = claims.role;

                var fromBranch = await dbContext.Branches
                    .FirstOrDefaultAsync(b => b.branch_id == userBranchId);

                if (fromBranch == null)
                    return ServiceResult.Fail("User branch not found");

                var toBranch = await dbContext.Branches
                    .FirstOrDefaultAsync(b => b.branch_id == dto.delivered_to_branch_id);

                if (toBranch == null)
                    return ServiceResult.Fail("Destination branch not found");

                var request = new Requests
                {
                    from_branch_id = fromBranch.branch_id,
                    to_branch_id = dto.delivered_to_branch_id,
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

                var approvals = new List<RequestApprovals>();

                approvals.Add(new RequestApprovals
                {
                    request_id = request.request_id,
                    stage = "OWNER",
                    approval_order = 2
                });
                if (claims.role.ToUpper() == "STAFF")
                {
                    approvals.Add(new RequestApprovals
                    {
                        request_id = request.request_id,
                        stage = "MANAGER",
                        approval_order = 1
                    });
                    request.request_status = "PENDING MANAGER";
                }
                else
                {
                    request.request_status = "PENDING OWNER";
                }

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
                    request.request_display_id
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