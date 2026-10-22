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

                if (((delivery.DeliveryStatus ?? string.Empty).ToLower() == "completed") ||
                    ((delivery.DeliveryStatus ?? string.Empty).ToLower() == "partial"))
                    return ServiceResult.Fail("Delivery already completed.");

                if (!((delivery.DeliveryStatus ?? string.Empty).ToLower() == "in transit"))
                    return ServiceResult.Fail("Delivery is not yet in transit.");

                if (delivery.DeliveryItems.Any(i => (i.Status ?? string.Empty).ToLower() != "in transit"))
                    return ServiceResult.Fail("One or more delivery items are not yet in transit.");

                if (delivery.Request == null || delivery.Request.RequestItems == null)
                    return ServiceResult.Fail("Associated request or request items not found for this delivery.");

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

                if (dto?.Items == null)
                {
                    await transaction.RollbackAsync();
                    return ServiceResult.Fail("No items provided to receive.");
                }

                var batch = new InventoryBatch
                {
                    DeliveryId = delivery.DeliveryId,
                    BranchId = branchId,
                    ExpiryDate = dto.ExpiryDate,
                    CreatedAt = DateTime.UtcNow
                };

                dbContext.InventoryBatch.Add(batch);

                await dbContext.SaveChangesAsync();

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

                    if (requestItem == null)
                    {
                        await transaction.RollbackAsync();
                        return ServiceResult.Fail($"Requested item not found in delivery {item.RequestItemId}");
                    }

                    var deliveryItem = delivery.DeliveryItems
                        .FirstOrDefault(d => d.ProductId == requestItem.ProductId);

                    if (deliveryItem == null)
                    {
                        await transaction.RollbackAsync();
                        return ServiceResult.Fail($"Delivery item not found {requestItem.ProductId}");
                    }

                    requestItem.ReceivedQty = item.ReceivedQty;
                    requestItem.ItemStatus =
                        item.ReceivedQty >= requestItem.RequestedQty
                            ? "COMPLETE"
                            : "PARTIAL";
                    requestItem.Remarks = item.Remarks;

                    deliveryItem.Status = "RECEIVED";

                    var inventory = await dbContext.Inventories
                        .FirstOrDefaultAsync(i =>
                            i.ProductId == requestItem.ProductId &&
                            i.BranchId == branchId);

                    if (inventory == null)
                    {
                        inventory = new Inventory
                        {
                            ProductId = requestItem.ProductId,
                            BranchId = branchId
                        };

                        dbContext.Inventories.Add(inventory);
                    }

                    dbContext.InventoryBatchItems.Add(new InventoryBatchItems
                    {
                        BatchId = batch.BatchId,
                        ProductId = requestItem.ProductId,
                        Quantity = item.ReceivedQty,
                        CreatedAt = DateTime.UtcNow
                    });
                }

                var requestItems = delivery.Request?.RequestItems ?? new List<RequestItems>();

                var allCompleteRequest = requestItems
                    .All(r => r.ReceivedQty >= r.RequestedQty);

                var anyPartialRequest = requestItems
                    .Any(r => r.ReceivedQty > 0 && r.ReceivedQty < r.RequestedQty);

                var deliveryItems = delivery.DeliveryItems ?? new List<DeliveryItems>();

                var allCompleteDeliveries = deliveryItems
                    .All(d => (d.Status ?? string.Empty).ToLower() == "received");

                var anyReceivedDeliveries = deliveryItems
                    .Any(d => (d.Status ?? string.Empty).ToLower() == "received");


                if (allCompleteRequest)
                {
                    delivery.Request.RequestStatus = "COMPLETED";
                }
                else if (anyPartialRequest)
                {
                    delivery.Request.RequestStatus = "PARTIAL";
                }
                else
                {
                    delivery.Request.RequestStatus = "PENDING";
                }


                if (allCompleteDeliveries)
                {
                    delivery.DeliveryStatus = "COMPLETED";
                }
                else if (anyReceivedDeliveries)
                {
                    delivery.DeliveryStatus = "PARTIAL";
                }
                else
                {
                    delivery.DeliveryStatus = "IN TRANSIT";
                }

                currentStage.Status = "RECEIVED";
                currentStage.ApproverId = int.Parse(claims.EmployeeId);
                currentStage.ApprovedAt = DateTime.UtcNow;
                currentStage.Remarks = "Delivery received";
                currentStage.ApproverName = claims.EmployeeName;

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    EmployeeDisplayId = claims.EmployeeDisplayId,
                    EmployeeName = claims.EmployeeName,
                    BranchLocation = claims.BranchLocation,
                    LogAction = $"Received Delivery ({delivery.DeliveryDisplayId})",
                    LogModule = "Delivery",
                    LogTimestamp = DateTime.UtcNow
                });

                await notificationService.NotifyBranch(
                    delivery.FromBranchId,
                    "Delivery Received",
                    $"Delivery {delivery.DeliveryDisplayId} has been received.",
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
                    batch.BatchId,
                    batch.BatchDisplayId,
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