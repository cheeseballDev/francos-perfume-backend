using InventorySystemBackend.Data;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.DeliveryServices
{
    public class DeliveryDispatchService
    {
        private readonly DatabaseContext dbContext;
        private readonly DeliveryInventoryService inventoryService;

        public DeliveryDispatchService(
            DatabaseContext dbContext,
            DeliveryInventoryService inventoryService)
        {
            this.dbContext = dbContext;
            this.inventoryService = inventoryService;
        }

        public async Task<ServiceResult> DispatchAsync(int deliveryId, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var currentBranch = Convert.ToInt32(claims.branchId);
                var delivery = await dbContext.Deliveries
                    .Include(d => d.DeliveryItems)
                    .FirstOrDefaultAsync(d => d.delivery_id == deliveryId);

                if (delivery == null)
                    return ServiceResult.Fail("Delivery not found");

                if (delivery.delivery_status == "IN TRANSIT")
                    return ServiceResult.Fail("Delivery has already been dispatched.");

                if (delivery.delivery_status == "COMPLETED" ||
                    delivery.delivery_status == "PARTIAL")
                    return ServiceResult.Fail("Delivery has already been received.");

                if (delivery.delivery_status != "PENDING DISPATCH")
                    return ServiceResult.Fail("Delivery is not ready for dispatch.");

                if (delivery.from_branch_id != currentBranch)
                    return ServiceResult.Fail("Dispatch is only allowed by the delivery's source branch.");

                var ownerBranchId = 1;

                if (delivery.from_branch_id != ownerBranchId)
                {
                    var productIds = delivery.DeliveryItems
                        .Select(i => i.product_id)
                        .ToList();

                    var inventoryTotals = await dbContext.InventoryBatchItems
                        .Where(b =>
                            productIds.Contains(b.product_id) &&
                            b.InventoryBatch.branch_id == delivery.from_branch_id)
                        .GroupBy(b => b.product_id)
                        .Select(g => new
                        {
                            ProductId = g.Key,
                            TotalQty = g.Sum(x => x.quantity)
                        })
                        .ToDictionaryAsync(
                            x => x.ProductId,
                            x => x.TotalQty);


                    foreach (var item in delivery.DeliveryItems)
                    {
                        inventoryTotals.TryGetValue(
                            item.product_id,
                            out var availableQty);

                        if (availableQty < item.quantity)
                        {
                            return ServiceResult.Fail(
                                $"Insufficient quantity for Product ID {item.product_id}");
                        }
                    }
                }

                if (delivery.from_branch_id != ownerBranchId)
                {
                    var error = await inventoryService.ProcessDeliveryItems(
                        delivery.DeliveryItems.ToList(),
                        delivery.from_branch_id);

                    if (error != null)
                        return ServiceResult.Fail(error);
                }


                delivery.delivery_status = "IN TRANSIT";


                var request = await dbContext.Requests
                    .FirstOrDefaultAsync(r => r.request_id == delivery.request_id);

                if (request != null)
                {
                    request.request_status = "IN TRANSIT";
                }


                foreach (var item in delivery.DeliveryItems)
                {
                    item.status = "IN TRANSIT";
                }


                dbContext.AuditLogs.Add(new AuditLogs
                {
                    employee_display_id = claims.employeeDisplayId,
                    branch_display_id = claims.branchDisplayId,
                    log_action = $"Dispatched Delivery {delivery.delivery_display_id}",
                    log_module = "Delivery",
                    log_timestamp = DateTime.UtcNow
                });


                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();


                return ServiceResult.Ok(new
                {
                    delivery.delivery_id,
                    delivery.delivery_status
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();

                //return ServiceResult.Fail(ex.Message);
                return ServiceResult.Fail(
        $"MAIN: {ex.Message}\nINNER: {ex.InnerException?.Message}");
            }
        }
    }
}