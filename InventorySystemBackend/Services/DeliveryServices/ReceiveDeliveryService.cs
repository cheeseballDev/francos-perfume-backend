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

                if (delivery.DeliveryStatus == "COMPLETED" || delivery.DeliveryStatus == "PARTIAL")
                    return ServiceResult.Fail("Delivery already completed.");

                var branchId = int.Parse(claims.branchId);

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
                    .All(r => r.ItemStatus == "COMPLETE");

                var allCompleteDeliveries = delivery.DeliveryItems
                    .All(d => d.Status == "RECEIVED");

                delivery.Request.RequestStatus = allCompleteRequest ? "COMPLETED" : "PARTIAL";

                delivery.DeliveryStatus = allCompleteDeliveries ? "COMPLETED" : "PARTIAL";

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
                    batch.BatchDisplayId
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