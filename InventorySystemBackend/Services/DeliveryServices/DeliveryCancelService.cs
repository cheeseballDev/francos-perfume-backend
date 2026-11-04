using InventorySystemBackend.Data;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.DeliveryServices
{
    public class DeliveryCancelService
    {
        private readonly DatabaseContext dbContext;
        private readonly NotificationService notificationService;

        public DeliveryCancelService(DatabaseContext dbContext, NotificationService notificationService)
        {
            this.dbContext = dbContext;
            this.notificationService = notificationService;
        }

        public async Task<ServiceResult> CancelDelivery(int deliveryId, ClaimsGetter claims)
        {
            await using var transaction =await dbContext.Database.BeginTransactionAsync();
            try
            {
                var userBranch = Convert.ToInt32(claims.BranchId);
                var role = claims.Role;

                var delivery = await dbContext.Deliveries
                    .Include(d => d.DeliveryItems)
                        .ThenInclude(di => di.DeliveryBatchItems)
                            .ThenInclude(dbi => dbi.InventoryBatchItems)
                    .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

                if (delivery == null)
                    return ServiceResult.Fail("Delivery not found");

                if(delivery.ToBranchId != userBranch && delivery.FromBranchId != userBranch)
                    return ServiceResult.Fail("Cannot cancel delivery that does not involve your branch");

                if (delivery.DeliveryStatus == "CANCELLED")
                    return ServiceResult.Fail("Delivery already cancelled");

                if (delivery.DeliveryStatus == "COMPLETED")
                    return ServiceResult.Fail("Delivered orders cannot be cancelled");

                if (delivery.DeliveryStatus != "PENDING DISPATCH")
                    return ServiceResult.Fail("Delivery can only be cancelled when it is still pending dispatch");

                if(role.ToUpper() != "OWNER")
                {
                    foreach (var deliveryItem in delivery.DeliveryItems)
                    {
                        foreach (var allocation in deliveryItem.DeliveryBatchItems)
                        {
                            allocation.InventoryBatchItems.Quantity += allocation.Quantity;
                        }
                    }
                }

                delivery.DeliveryStatus = "CANCELLED";
                
                var request = await dbContext.Requests
                    .Include(r => r.RequestItems)
                    .FirstOrDefaultAsync(r => r.RequestId == delivery.RequestId);

                if(request == null)
                    return ServiceResult.Fail("Request not found");

                request.RequestStatus = "DELIVERY CANCELLED";

                var requestApproval = await dbContext.RequestApprovals
                    .FirstOrDefaultAsync(ra => ra.DeliveryId == delivery.DeliveryId && ra.Status == "PENDING");

                if(requestApproval == null)
                {
                    return ServiceResult.Fail("Delivery not found in request approvals");
                }

                requestApproval.Status = "CANCELLED";
                requestApproval.Remarks = $"Delivery cancelled by {claims.EmployeeDisplayId}";
                requestApproval.ApproverId = int.Parse(claims.EmployeeId);
                requestApproval.ApprovedAt = DateTime.UtcNow;
                requestApproval.ApproverName = claims.EmployeeName;

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    EmployeeDisplayId = claims.EmployeeDisplayId,
                    EmployeeName = claims.EmployeeName,
                    BranchLocation = claims.BranchLocation,
                    LogAction = $"Cancelled Delivery ({delivery.DeliveryDisplayId})",
                    LogModule = "Delivery",
                    LogTimestamp = DateTime.UtcNow
                });

                await notificationService.NotifyBranch(
                   request.FromBranchId,
                   "Delivery Cancelled",
                   $"Delivery {delivery.DeliveryDisplayId} has been cancelled.",
                   "DELIVERY",
                   delivery.DeliveryId.ToString()
               );


                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return ServiceResult.Ok(new 
                {
                    delivery.DeliveryId,
                    delivery.DeliveryStatus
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