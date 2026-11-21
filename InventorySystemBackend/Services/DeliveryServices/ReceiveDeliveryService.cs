using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.DeliveryDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.DeliveryServices
{
    public class ReceiveDeliveryService
    {
        private readonly DatabaseContext dbContext;
        private readonly NotificationService notificationService;


        public ReceiveDeliveryService(DatabaseContext dbContext, NotificationService notificationService)
        {
            this.dbContext = dbContext;
            this.notificationService = notificationService;
        }

        public async Task<ServiceResult> ReceiveDeliveryAsync(int deliveryId, ReceiveDeliveryDTO dto, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var delivery = await dbContext.Deliveries
                    .Include(d => d.Request)
                        .ThenInclude(r => r.RequestItems)
                    .Include(d => d.DeliveryItems)
                    .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

                if (delivery == null)
                    return ServiceResult.Fail("Delivery not found.");

                var currentStatus = (delivery.DeliveryStatus ?? string.Empty).ToUpper();

                if (currentStatus == "COMPLETED" || currentStatus == "PARTIAL" || currentStatus == "NOT RECEIVED")
                    return ServiceResult.Fail("This delivery has already been received.");

                if (!((delivery.DeliveryStatus ?? string.Empty).ToLower() == "in transit"))
                    return ServiceResult.Fail("Delivery is not yet in transit.");

                if (delivery.DeliveryItems.Any(i => (i.Status ?? string.Empty).ToLower() != "in transit"))
                    return ServiceResult.Fail("One or more delivery items are not yet in transit.");

                if (delivery.Request == null || delivery.Request.RequestItems == null)
                    return ServiceResult.Fail("Associated request or request items not found for this delivery.");

                if (dto?.Items == null)
                {
                    await transaction.RollbackAsync();
                    return ServiceResult.Fail("No items provided to receive.");
                }

                var sentIds = dto.Items.Select(i => i.RequestItemId).ToHashSet();
                var expected = delivery.Request.RequestItems.Where(r => delivery.DeliveryItems.Any(d => d.ProductId == r.ProductId && d.Quantity > 0));
                if (expected.Any(r => !sentIds.Contains(r.RequestItemId)))
                    return ServiceResult.Fail("Enter a received quantity for every item (0 if it did not arrive).");

                if (!int.TryParse(claims.BranchId, out var branchId))
                {
                    await transaction.RollbackAsync();
                    return ServiceResult.Fail("Invalid branch id in claims.");
                }

                if (branchId != delivery.ToBranchId)
                {
                    await transaction.RollbackAsync();
                    return ServiceResult.Fail("Only the receiving branch can receive this delivery.");
                }

                var request = await dbContext.Requests
                    .Include(r => r.RequestApprovals)
                    .FirstOrDefaultAsync(r => r.RequestId == delivery.RequestId);

                if (request == null)
                    return ServiceResult.Fail("Request not found.");

                var currentStage = request.RequestApprovals
                    .Where(a =>
                        a.Stage == "TRANSIT" &&
                        a.Status == "IN TRANSIT" &&
                        a.DeliveryId == delivery.DeliveryId)
                    .OrderBy(a => a.ApprovalOrder)
                    .FirstOrDefault();

                if (currentStage == null)
                {
                    return ServiceResult.Fail("No pending transit stage found for this delivery.");
                }

                var anyReceived = dto.Items.Any(i => i.ReceivedQty > 0);
                InventoryBatch? batch = null;

                if (anyReceived)
                {
                    batch = new InventoryBatch
                    {
                        DeliveryId = delivery.DeliveryId,
                        BranchId = branchId,
                        ExpiryDate = FilipinoTime.StartOfDayUtc(FilipinoTime.NowPh.AddMonths(1)),
                        CreatedAt = DateTime.UtcNow
                    };
                    dbContext.InventoryBatch.Add(batch);
                    await dbContext.SaveChangesAsync();
                }

                var allReceivedInFull = true;

                foreach (var item in dto.Items)
                {
                    var requestItem = delivery.Request.RequestItems.FirstOrDefault(r => r.RequestItemId == item.RequestItemId);
                    if (requestItem == null)
                        return ServiceResult.Fail($"Item {item.RequestItemId} is not part of this delivery.");

                    var deliveryItem = delivery.DeliveryItems.FirstOrDefault(d => d.ProductId == requestItem.ProductId);
                    if (deliveryItem == null)
                        return ServiceResult.Fail($"Delivery item not found for product {requestItem.ProductId}.");

                    if (item.ReceivedQty < 0 || item.ReceivedQty > deliveryItem.Quantity)
                        return ServiceResult.Fail($"Received quantity must be between 0 and {deliveryItem.Quantity}.");

                    if (item.ReceivedQty < deliveryItem.Quantity)
                        allReceivedInFull = false;

                    requestItem.ReceivedQty = item.ReceivedQty;
                    requestItem.ItemStatus =
                        item.ReceivedQty == 0 ? "NOT RECEIVED"
                        : item.ReceivedQty >= requestItem.RequestedQty ? "COMPLETE" : "PARTIAL";
                    requestItem.Remarks = item.Remarks;

                    deliveryItem.Status = item.ReceivedQty == 0 ? "NOT RECEIVED" : "RECEIVED";

                    if (item.ReceivedQty > 0)
                    {
                        var inventory = await dbContext.Inventories
                            .FirstOrDefaultAsync(i =>
                                i.ProductId == requestItem.ProductId &&
                                i.BranchId == branchId);

                        if (inventory == null)
                        {
                            dbContext.Inventories.Add(new Inventory
                            {
                                ProductId = requestItem.ProductId,
                                BranchId = branchId
                            });
                        }

                        dbContext.InventoryBatchItems.Add(new InventoryBatchItems
                        {
                            BatchId = batch!.BatchId,
                            ProductId = requestItem.ProductId,
                            Quantity = item.ReceivedQty,
                            CreatedAt = DateTime.UtcNow
                        });
                    }
                }

                var totalReceived = dto.Items.Sum(i => i.ReceivedQty);

                if (totalReceived == 0)
                {
                    delivery.Request.RequestStatus = "NOT RECEIVED";
                    delivery.DeliveryStatus = "NOT RECEIVED";
                }
                else if (allReceivedInFull)
                {
                    delivery.DeliveryStatus = "COMPLETED";
                    delivery.Request.RequestStatus = "COMPLETED";
                }
                else
                {
                    delivery.DeliveryStatus = "PARTIAL";
                    delivery.Request.RequestStatus = "PARTIAL";
                }

                delivery.Comments = dto.Comments;
                currentStage.Status = "RECEIVED";
                currentStage.ApproverId = int.Parse(claims.EmployeeId);
                currentStage.ApprovedAt = DateTime.UtcNow;
                currentStage.Remarks = totalReceived == 0 ? "Delivery not received" : "Delivery received";
                currentStage.ApproverName = claims.EmployeeName;

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    EmployeeDisplayId = claims.EmployeeDisplayId,
                    EmployeeName = claims.EmployeeName,
                    BranchLocation = claims.BranchLocation,
                    LogAction = totalReceived == 0
                           ? $"Marked Delivery as Not Received ({delivery.DeliveryDisplayId})"
                           : $"Received Delivery ({delivery.DeliveryDisplayId})",
                    LogModule = "Delivery",
                    LogTimestamp = DateTime.UtcNow
                });

                await notificationService.NotifyBranch(
                    delivery.FromBranchId,
                    totalReceived == 0 ? "Delivery Not Received" : "Delivery Received",
                    totalReceived == 0
                        ? $"Delivery {delivery.DeliveryDisplayId} was not received by {claims.BranchLocation}."
                        : $"Delivery {delivery.DeliveryDisplayId} has been received.",
                    "DELIVERY",
                    delivery.DeliveryId.ToString()
                );

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return ServiceResult.Ok(new
                {
                    delivery.DeliveryId,
                    delivery.DeliveryDisplayId,
                    delivery.DeliveryStatus,
                    BatchId = batch?.BatchId,
                    BatchDisplayId = batch?.BatchDisplayId,
                    Items = delivery.Request.RequestItems.Select(r => new
                    {
                        r.RequestItemId,
                        r.ProductId,
                        r.RequestedQty,
                        r.ReceivedQty,
                        r.ItemStatus,
                        r.Remarks
                    })
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                return ServiceResult.Fail(
                    ex.InnerException?.Message ?? ex.Message);
            }
        }
    }
}