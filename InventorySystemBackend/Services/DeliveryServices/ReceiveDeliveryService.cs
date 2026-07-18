using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.DeliveryDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.DeliveryServices
{
    public class ReceiveDeliveryService
    {
        private readonly DatabaseContext dbContext;

        public ReceiveDeliveryService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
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

                if (string.Equals(delivery.DeliveryStatus, "COMPLETED", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(delivery.DeliveryStatus, "PARTIAL", StringComparison.OrdinalIgnoreCase))
                    return ServiceResult.Fail("Delivery already completed.");

                if (!string.Equals(delivery.DeliveryStatus, "IN TRANSIT", StringComparison.OrdinalIgnoreCase))
                    return ServiceResult.Fail("Delivery is not yet in transit.");

                if (delivery.DeliveryItems.Any(i => !string.Equals(i.Status, "IN TRANSIT", StringComparison.OrdinalIgnoreCase)))
                    return ServiceResult.Fail("One or more delivery items are not yet in transit.");

                if (delivery.Request == null || delivery.Request.RequestItems == null)
                    return ServiceResult.Fail("Associated request or request items not found for this delivery.");

                var branchId = int.Parse(claims.branchId);

                if (branchId != delivery.ToBranchId)
                    return ServiceResult.Fail("Only the receiving branch can receive this delivery.");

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
                    var requestItem = delivery.Request.RequestItems
                        .FirstOrDefault(r => r.RequestItemId == item.RequestItemId);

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

                var allCompleteRequest = delivery.Request.RequestItems
                    .All(r => r.ReceivedQty >= r.RequestedQty);

                var anyPartialRequest = delivery.Request.RequestItems
                    .Any(r => r.ReceivedQty > 0 && r.ReceivedQty < r.RequestedQty);

                var allCompleteDeliveries = delivery.DeliveryItems
                    .All(d => d.Status == "RECEIVED");

                var anyReceivedDeliveries = delivery.DeliveryItems
                    .Any(d => d.Status == "RECEIVED");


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

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    EmployeeDisplayId = claims.employeeDisplayId,
                    BranchDisplayId = claims.branchDisplayId,
                    LogAction = $"Received Delivery ({delivery.DeliveryDisplayId})",
                    LogModule = "Delivery",
                    LogTimestamp = DateTime.UtcNow
                });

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