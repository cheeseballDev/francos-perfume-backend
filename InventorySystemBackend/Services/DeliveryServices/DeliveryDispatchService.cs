using InventorySystemBackend.Data;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.DeliveryServices
{
    public class DeliveryDispatchService
    {
        private readonly DatabaseContext dbContext;
        private readonly DeliveryInventoryService inventoryService;
        private readonly NotificationService notificationService;

        public DeliveryDispatchService(
            DatabaseContext dbContext,
            DeliveryInventoryService inventoryService,
            NotificationService notificationService)
        {
            this.dbContext = dbContext;
            this.inventoryService = inventoryService;
            this.notificationService = notificationService;
        }

        public async Task<ServiceResult> DispatchAsync(int deliveryId, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var currentBranch = Convert.ToInt32(claims.BranchId);
                var delivery = await dbContext.Deliveries
                    .Include(d => d.DeliveryItems)
                    .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

                if (delivery == null)
                    return ServiceResult.Fail("Delivery not found");

                if (delivery.DeliveryStatus == "IN TRANSIT")
                    return ServiceResult.Fail("Delivery has already been dispatched.");

                if (delivery.DeliveryStatus == "COMPLETED" ||
                    delivery.DeliveryStatus == "PARTIAL")
                    return ServiceResult.Fail("Delivery has already been received.");

                if (delivery.DeliveryStatus != "PENDING DISPATCH")
                    return ServiceResult.Fail("Delivery is not ready for dispatch.");

                if (delivery.FromBranchId != currentBranch)
                    return ServiceResult.Fail("Dispatch is only allowed by the delivery's source branch.");

                var request = await dbContext.Requests
                    .Include(r => r.RequestApprovals)
                    .FirstOrDefaultAsync(r => r.RequestId == delivery.RequestId);

                if (request == null)
                    return ServiceResult.Fail("Request not found.");

                var currentStage = request.RequestApprovals
                    .Where(a =>
                        a.Stage == "DISPATCH" &&
                        a.Status == "PENDING")
                    .OrderBy(a => a.ApprovalOrder)
                    .FirstOrDefault();

                if (currentStage == null)
                    return ServiceResult.Fail("No pending dispatch approval found.");

                var ownerBranchId = 1;

                if (delivery.FromBranchId != ownerBranchId)
                {
                    var productIds = delivery.DeliveryItems
                        .Select(i => i.ProductId)
                        .ToList();

                    var inventoryTotals = await dbContext.InventoryBatchItems
                        .Where(b =>
                            productIds.Contains(b.ProductId) &&
                            b.InventoryBatch.BranchId == delivery.FromBranchId)
                        .GroupBy(b => b.ProductId)
                        .Select(g => new
                        {
                            ProductId = g.Key,
                            TotalQty = g.Sum(x => x.Quantity)
                        })
                        .ToDictionaryAsync(
                            x => x.ProductId,
                            x => x.TotalQty);


                    foreach (var item in delivery.DeliveryItems)
                    {
                        inventoryTotals.TryGetValue(
                            item.ProductId,
                            out var availableQty);

                        if (availableQty < item.Quantity)
                        {
                            return ServiceResult.Fail(
                                $"Insufficient quantity for Product ID {item.ProductId}");
                        }
                    }
                }

                if (delivery.FromBranchId != ownerBranchId)
                {
                    var error = await inventoryService.ProcessDeliveryItems(
                        delivery.DeliveryItems.ToList(),
                        delivery.FromBranchId);

                    if (error != null)
                        return ServiceResult.Fail(error);
                }


                delivery.DeliveryStatus = "IN TRANSIT";

                if (request != null)
                {
                    request.RequestStatus = "IN TRANSIT";
                }


                foreach (var item in delivery.DeliveryItems)
                {
                    item.Status = "IN TRANSIT";
                }

                currentStage.Status = "DISPATCHED";
                currentStage.ApproverId = Convert.ToInt32(claims.EmployeeId);
                currentStage.ApprovedAt = DateTime.UtcNow;
                currentStage.Remarks = "Delivery dispatched";
                currentStage.ApproverName = claims.EmployeeName;
                var requesterId = currentStage.RequesterEmployeeId;
                var fromBranchId = request.FromBranchId;
                var toBranchId = request.ToBranchId;

                dbContext.RequestApprovals.Add(new RequestApprovals
                {
                    ApprovalOrder = 5,
                    RequestId = delivery.RequestId,
                    Stage = "TRANSIT",
                    Status = "IN TRANSIT",
                    Remarks = "Delivery dispatched, to be received",
                    RequesterEmployeeId = requesterId,
                    FromBranchId = fromBranchId,
                    ToBranchId = toBranchId,
                    DeliveryId = delivery.DeliveryId,
                    ApproverName = claims.EmployeeName
                });

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    EmployeeDisplayId = claims.EmployeeDisplayId,
                    EmployeeName = claims.EmployeeName,
                    BranchLocation = claims.BranchLocation,
                    LogAction = $"Dispatched Delivery {delivery.DeliveryDisplayId}",
                    LogModule = "Delivery",
                    LogTimestamp = DateTime.UtcNow
                });

                await notificationService.NotifyBranch(
                    delivery.ToBranchId,
                    "Delivery In Transit",
                    $"Delivery {delivery.DeliveryDisplayId} is on its way to your branch.",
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