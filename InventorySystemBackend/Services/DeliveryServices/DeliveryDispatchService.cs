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
                var delivery = await dbContext.Deliveries
                    .Include(d => d.DeliveryItems)
                    .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

                if (delivery == null)
                    return ServiceResult.Fail("Delivery not found");

                if (delivery.DeliveryStatus != "PENDING DISPATCH")
                    return ServiceResult.Fail("Delivery is not ready for dispatch");

                var error = await inventoryService.ProcessDeliveryItems(
                    delivery.DeliveryItems.ToList(),
                    delivery.FromBranchId);

                if (error != null)
                    return ServiceResult.Fail(error);

                delivery.DeliveryStatus = "IN TRANSIT";

                var request = await dbContext.Requests
                    .FirstOrDefaultAsync(r => r.RequestId == delivery.RequestId);

                if (request != null)
                {
                    request.RequestStatus = "IN TRANSIT";
                }

                foreach (var item in delivery.DeliveryItems)
                {
                    item.Status = "IN TRANSIT";
                }

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    EmployeeDisplayId = claims.employeeDisplayId,
                    BranchDisplayId = claims.branchDisplayId,
                    LogAction = $"Dispatched Delivery {delivery.DeliveryDisplayId}",
                    LogModule = "Delivery",
                    LogTimestamp = DateTime.UtcNow
                });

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