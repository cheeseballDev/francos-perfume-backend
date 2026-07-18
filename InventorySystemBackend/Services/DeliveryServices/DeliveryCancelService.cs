using InventorySystemBackend.Data;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.DeliveryServices
{
    public class DeliveryCancelService
    {
        private readonly DatabaseContext dbContext;

        public DeliveryCancelService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> CancelDelivery(int deliveryId, ClaimsGetter claims)
        {
            await using var transaction =await dbContext.Database.BeginTransactionAsync();
            try
            {
                var userBranch = Convert.ToInt32(claims.branchId);
                var role = claims.role;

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