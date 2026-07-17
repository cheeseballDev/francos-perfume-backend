using Microsoft.EntityFrameworkCore;
using InventorySystemBackend.Data;

namespace InventorySystemBackend.Services.DeliveryServices
{
    public class CloseRequestService
    {
        private readonly DatabaseContext dbContext;
        public CloseRequestService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> CloseRequestAsync(int requestId)
        {
            var request = await dbContext.Requests
                .Include(r => r.RequestItems)
                .FirstOrDefaultAsync(r => r.RequestId == requestId);

            if (request == null)
                return ServiceResult.Fail("Request not found");

            var hasPendingItems = request.RequestItems
                .Any(i =>
                    i.ItemStatus != "COMPLETE" &&
                    i.ItemStatus != "PARTIAL");

            if (hasPendingItems)
                return ServiceResult.Fail("Cannot close request. Items still pending.");

            var hasActiveDeliveries = await dbContext.Deliveries
                .AnyAsync(d =>
                    d.RequestId == requestId &&
                    d.DeliveryStatus != "COMPLETED");

            if (hasActiveDeliveries)
                return ServiceResult.Fail("Cannot close request. Delivery still in progress.");

            var isPartial = request.RequestItems
                .Any(i => i.ReceivedQty < i.RequestedQty);

            request.RequestStatus =
                isPartial
                    ? "CLOSED PARTIAL"
                    : "CLOSED";

            request.RequestComment =
                isPartial
                    ? "Closed with partial fulfillment"
                    : null;

            await dbContext.SaveChangesAsync();

            return ServiceResult.Ok("Request closed");
        }
    }
}
