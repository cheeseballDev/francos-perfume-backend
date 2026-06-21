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

        public async Task AutoApproveStagesAsync(Requests request, ClaimsGetter claims)
        {
            var userId = int.Parse(claims.employeeId);
            var role = claims.role;

            if (role == "OWNER")
            {
                var ownerApproval = request.RequestApprovals
                    .FirstOrDefault(a => a.stage == "OWNER" && a.status == "PENDING");

                if (ownerApproval != null)
                {
                    ownerApproval.status = "APPROVED";
                    ownerApproval.approver_id = userId;
                    ownerApproval.approved_at = DateTime.UtcNow;
                    ownerApproval.remarks = "Auto-approved by owner";
                }
            }
            else if (role == "MANAGER")
            {
                var managerApproval = request.RequestApprovals
                    .FirstOrDefault(a => a.stage == "FULFILLING_MANAGER" && a.status == "PENDING");

                if (managerApproval != null)
                {
                    managerApproval.status = "APPROVED";
                    managerApproval.approver_id = userId;
                    managerApproval.approved_at = DateTime.UtcNow;
                    managerApproval.remarks = "Auto-approved because requester is manager";
                }
            }

            AdvanceRequestStatus(request);

            dbContext.AuditLogs.Add(new AuditLogs
            {
                employee_display_id = claims.employeeDisplayId,
                branch_display_id = claims.branchDisplayId,
                log_action = $"Applied automatic approval rules for Request {request.request_display_id}",
                log_module = "Request Approval",
                log_timestamp = DateTime.UtcNow
            });

            await dbContext.SaveChangesAsync();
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

                if (currentApproval.stage == "OWNER" && userRole != "OWNER")
                    return ServiceResult.Fail("Only owner can approve this stage");

                if (currentApproval.stage == "REQUESTING_MANAGER")
                {
                    bool isRequestingManager =
                        userRole == "MANAGER" &&
                        userBranchId == request.to_branch_id;

                    if (!isRequestingManager && userRole != "OWNER")
                        return ServiceResult.Fail("Only requesting branch manager can approve");
                }
                else if (currentApproval.stage == "FULFILLING_MANAGER")
                {
                    bool valid =
                        userRole == "MANAGER" &&
                        userBranchId == request.from_branch_id;

                    if (!valid)
                        return ServiceResult.Fail("Only fulfilling branch manager can approve");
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

                if (request.request_status == "APPROVED")
                {
                    var existingDelivery = await dbContext.Deliveries
                        .AnyAsync(d => d.request_id == request.request_id);

                    if (!existingDelivery)
                    {
                        await createFromRequestService.CreateFromRequestAsync(request.request_id, claims);
                    }
                }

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

                if (currentApproval.stage == "OWNER" && userRole != "OWNER")
                    return ServiceResult.Fail("Only owner can reject");

                if (currentApproval.stage == "REQUESTING_MANAGER")
                {
                    bool valid =
                        userRole == "MANAGER" &&
                        userBranchId == request.to_branch_id;

                    if (!valid && userRole != "OWNER")
                        return ServiceResult.Fail("Only requesting branch manager can reject");
                }
                else if (currentApproval.stage == "FULFILLING_MANAGER")
                {
                    bool valid =
                        userRole == "MANAGER" &&
                        userBranchId == request.from_branch_id;

                    if (!valid)
                        return ServiceResult.Fail("Only fulfilling branch manager can reject");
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