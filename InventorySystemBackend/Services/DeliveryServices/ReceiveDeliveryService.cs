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
                    .FirstOrDefaultAsync(d => d.delivery_id == deliveryId);

                if (delivery == null)
                    return ServiceResult.Fail("Delivery not found.");

                if (delivery.delivery_status == "COMPLETED" || delivery.delivery_status == "PARTIAL")
                    return ServiceResult.Fail("Delivery already completed.");

                var branchId = int.Parse(claims.branchId);

                var batch = new InventoryBatch
                {
                    delivery_id = delivery.delivery_id,
                    branch_id = branchId,
                    expiry_date = dto.ExpiryDate,
                    created_at = DateTime.UtcNow
                };

                dbContext.InventoryBatch.Add(batch);

                await dbContext.SaveChangesAsync();

                foreach (var item in dto.Items)
                {
                    var requestItem = delivery.Request.RequestItems
                        .FirstOrDefault(r => r.request_item_id == item.RequestItemId);

                    if (requestItem == null)
                    {
                        await transaction.RollbackAsync();
                        return ServiceResult.Fail($"Requested item not found in delivery {item.RequestItemId}");
                    }

                    var deliveryItem = delivery.DeliveryItems
                        .FirstOrDefault(d => d.product_id == requestItem.product_id);

                    if (deliveryItem == null)
                    {
                        await transaction.RollbackAsync();
                        return ServiceResult.Fail($"Delivery item not found {requestItem.product_id}");
                    }

                    requestItem.received_qty = item.ReceivedQty;
                    requestItem.item_status =
                        item.ReceivedQty >= requestItem.requested_qty
                            ? "COMPLETE"
                            : "PARTIAL";
                    requestItem.remarks = item.Remarks;

                    deliveryItem.status = "RECEIVED";

                    var inventory = await dbContext.Inventories
                        .FirstOrDefaultAsync(i =>
                            i.product_id == requestItem.product_id &&
                            i.branch_id == branchId);

                    if (inventory == null)
                    {
                        inventory = new Inventory
                        {
                            product_id = requestItem.product_id,
                            branch_id = branchId
                        };

                        dbContext.Inventories.Add(inventory);
                    }

                    dbContext.InventoryBatchItems.Add(new InventoryBatchItems
                    {
                        batch_id = batch.batch_id,
                        product_id = requestItem.product_id,
                        quantity = item.ReceivedQty,
                        created_at = DateTime.UtcNow
                    });
                }

                var allCompleteRequest = delivery.Request.RequestItems
                    .All(r => r.item_status == "COMPLETE");

                var allCompleteDeliveries = delivery.DeliveryItems
                    .All(d => d.status == "RECEIVED");

                delivery.Request.request_status = allCompleteRequest ? "COMPLETED" : "PARTIAL";

                delivery.delivery_status = allCompleteDeliveries ? "COMPLETED" : "PARTIAL";

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    employee_display_id = claims.employeeDisplayId,
                    branch_display_id = claims.branchDisplayId,
                    log_action = $"Received Delivery ({delivery.delivery_display_id})",
                    log_module = "Delivery",
                    log_timestamp = DateTime.UtcNow
                });

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return ServiceResult.Ok(new
                {
                    delivery.delivery_id,
                    delivery.delivery_display_id,
                    delivery.delivery_status,
                    batch.batch_id,
                    batch.batch_display_id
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