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

        public async Task<string?> CancelDelivery(int deliveryId)
        {
            await using var transaction =
                await dbContext.Database.BeginTransactionAsync();

            try
            {
                var delivery = await dbContext.Deliveries
                    .Include(d => d.DeliveryItems)
                        .ThenInclude(di => di.DeliveryBatchItems)
                            .ThenInclude(dbi => dbi.InventoryBatchItems)
                    .FirstOrDefaultAsync(d => d.delivery_id == deliveryId);

                if (delivery == null)
                    return "Delivery not found";

                if (delivery.delivery_status == "CANCELLED")
                    return "Delivery already cancelled";

                if (delivery.delivery_status == "COMPLETED")
                    return "Delivered orders cannot be cancelled";

                foreach (var deliveryItem in delivery.DeliveryItems)
                {
                    foreach (var allocation in deliveryItem.DeliveryBatchItems)
                    {
                        allocation.InventoryBatchItems.quantity += allocation.quantity;
                    }
                }

                delivery.delivery_status = "CANCELLED";

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return null;
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return $"Failed to cancel delivery: {ex.Message}";
            }
        }
    }
}