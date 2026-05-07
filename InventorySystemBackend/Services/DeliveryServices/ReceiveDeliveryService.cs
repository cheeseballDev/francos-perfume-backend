using InventorySystemBackend.DTOs.DeliveryDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;
using InventorySystemBackend.Data;

namespace InventorySystemBackend.Services.DeliveryServices
{
    public class ReceiveDeliveryService
    {
        private readonly DatabaseContext dbContext;
        public ReceiveDeliveryService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }
    
        public async Task<ServiceResult> ReceiveDeliveryAsync(
            int deliveryId,
            ReceiveDeliveryDTO dto,
            ClaimsGetter claims)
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
                    return ServiceResult.Fail("Delivery not found");

                if (delivery.delivery_status == "COMPLETED")
                    return ServiceResult.Fail("Delivery already completed");

                var branchId = int.Parse(claims.branchId);

                var batch = new InventoryBatch
                {
                    delivery_id = delivery.delivery_id,
                    branch_id = branchId,
                    created_at = DateTime.UtcNow
                };

                dbContext.InventoryBatch.Add(batch);
                await dbContext.SaveChangesAsync();

                foreach (var item in dto.items)
                {
                    var requestItem = delivery.Request.RequestItems
                        .FirstOrDefault(r =>
                            r.request_item_id == item.request_item_id);

                    if (requestItem == null)
                        continue;

                    var deliveryItem = delivery.DeliveryItems
                        .FirstOrDefault(d =>
                            d.product_id == requestItem.product_id);

                    if (deliveryItem == null)
                        continue;

                    requestItem.received_qty = item.received_qty;

                    requestItem.item_status =
                        item.received_qty == requestItem.requested_qty
                            ? "COMPLETE"
                            : "PARTIAL";

                    requestItem.remarks = item.remarks;

                    deliveryItem.status = "RECEIVED";

                    var inventory = await dbContext.Inventories
                        .FirstOrDefaultAsync(i =>
                            i.product_id == requestItem.product_id &&
                            i.branch_id == branchId);

                    if (inventory == null)
                    {
                        dbContext.Inventories.Add(new Inventory
                        {
                            product_id = requestItem.product_id,
                            branch_id = branchId,
                            product_qty = item.received_qty
                        });
                    }
                    else
                    {
                        inventory.product_qty += item.received_qty;
                    }

                    dbContext.InventoryBatchItems.Add(new InventoryBatchItems
                    {
                        batch_id = batch.batch_id,
                        product_id = requestItem.product_id,
                        quantity = item.received_qty,
                        expiry_date = DateTime.Now.AddMonths(1),
                        created_at = DateTime.UtcNow
                    });
                }

                var allComplete = delivery.Request.RequestItems
                    .All(r => r.item_status == "COMPLETE");

                delivery.Request.request_status =
                    allComplete
                        ? "COMPLETED"
                        : "PARTIAL";

                delivery.delivery_status = "COMPLETED";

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
                return ServiceResult.Fail(ex.Message);
            }
        }
    }
}
