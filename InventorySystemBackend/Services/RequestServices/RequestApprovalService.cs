using InventorySystemBackend.Data;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.RequestServices
{
    public class RequestApprovalService
    {
        private readonly DatabaseContext dbContext;

        public RequestApprovalService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> ApproveRequestAsync(
            int requestId,
            ClaimsGetter claims,
            string? remarks = null)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var userId = int.Parse(claims.employeeId);
                var userRole = claims.role;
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
                        return ServiceResult.Fail("Only owner can approve this stage");
                }

                else if (currentApproval.stage == "REQUESTER_MANAGER")
                {
                    var isManager =
                        userRole == "MANAGER";

                    var sameBranch =
                        userBranchId == request.to_branch_id;

                    if (!isManager || !sameBranch)
                        return ServiceResult.Fail("Only requesting branch manager can approve");
                }

                else if (currentApproval.stage == "FULFILLING_MANAGER")
                {
                    var isManager =
                        userRole == "MANAGER";

                    var sameBranch =
                        userBranchId == request.from_branch_id;

                    if (!isManager || !sameBranch)
                        return ServiceResult.Fail("Only fulfilling branch manager can approve");
                }

                currentApproval.status = "APPROVED";
                currentApproval.approver_id = userId;
                currentApproval.approved_at = DateTime.UtcNow;
                currentApproval.remarks = remarks;

                var nextApproval = request.RequestApprovals
                    .Where(a =>
                        a.status == "PENDING" &&
                        a.approval_order > currentApproval.approval_order)
                    .OrderBy(a => a.approval_order)
                    .FirstOrDefault();

                if (nextApproval == null)
                {
                    request.request_status = "APPROVED";
                }
                else
                {
                    request.request_status = $"PENDING {nextApproval.stage}";
                }

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    employee_display_id = claims.employeeDisplayId,
                    branch_display_id = claims.branchDisplayId,
                    log_action = $"Approved Request {request.request_display_id}",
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

        public async Task<ServiceResult> RejectRequestAsync(
            int requestId,
            ClaimsGetter claims,
            string remarks)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var userId = int.Parse(claims.employeeId);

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