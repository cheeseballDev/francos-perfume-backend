using InventorySystemBackend.Data;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.RequestServices
{
    public class CancelRequestService
    {
        private readonly DatabaseContext dbContext;
        private readonly NotificationService notificationService;

        public CancelRequestService(DatabaseContext dbContext, NotificationService notificationService)
        {
            this.dbContext = dbContext;
            this.notificationService = notificationService;
        }

        public async Task<ServiceResult> CancelRequestAsync(int requestId, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var userId = int.Parse(claims.EmployeeId);
                var userBranchId = int.Parse(claims.BranchId);

                var request = await dbContext.Requests
                    .FirstOrDefaultAsync(r => r.RequestId == requestId);

                if (request == null)
                    return ServiceResult.Fail("Request not found");

                if (request.RequestStatus != "PENDING")
                    return ServiceResult.Fail("Cannot cancel a request that is already beyond the PENDING status.");

                var employee = await dbContext.EmployeeProfiles
                    .FirstOrDefaultAsync(e => e.EmployeeId == userId);

                var requestorId = await dbContext.Requests
                    .Where(r => r.RequestId == requestId)
                    .Select(r => r.RequestorEmployeeId)
                    .FirstOrDefaultAsync();

                var requestor = await dbContext.EmployeeProfiles
                    .FirstOrDefaultAsync(e => e.EmployeeId == requestorId);

                if (requestor == null || employee == null)
                    return ServiceResult.Fail("Employee profile not found.");

                if (requestor.BranchId != employee.BranchId && claims.Role.ToUpper() != "OWNER")
                    return ServiceResult.Fail("Only the branch that created the request or the owner can cancel this request.");

                request.RequestStatus = "CANCELLED";

                var requestItems = await dbContext.RequestItems
                    .Where(ri =>
                        ri.RequestId == request.RequestId &&
                        ri.ItemStatus == "PENDING")
                    .ToListAsync();

                foreach (var item in requestItems)
                    item.ItemStatus = "CANCELLED";

                var approvals = await dbContext.RequestApprovals
                    .Where(ra =>
                        ra.RequestId == request.RequestId &&
                        ra.Status == "PENDING")
                    .ToListAsync();

                foreach (var approval in approvals)
                {
                    approval.Status = "CANCELLED";
                    approval.Remarks = $"Request cancelled by {claims.EmployeeDisplayId}";
                    approval.ApproverId = int.Parse(claims.EmployeeId);
                    approval.ApprovedAt = DateTime.UtcNow;
                    approval.ApproverName = claims.EmployeeName;
                }

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    EmployeeDisplayId = claims.EmployeeDisplayId ?? string.Empty,
                    EmployeeName = claims.EmployeeName ?? string.Empty,
                    BranchLocation = claims.BranchLocation ?? string.Empty,
                    LogAction = $"Cancelled request ({request.RequestDisplayId})",
                    LogModule = "Request Management",
                    LogTimestamp = DateTime.UtcNow
                });

                await notificationService.NotifyBranch(
                    request.FromBranchId,
                    "Request Cancelled",
                    $"Request {request.RequestDisplayId} has been cancelled.",
                    "REQUEST",
                    request.RequestId.ToString()
                );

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
                return ServiceResult.Fail(ex.ToString());
            }
        }
    }
}