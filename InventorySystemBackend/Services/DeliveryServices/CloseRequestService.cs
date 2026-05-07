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
                .FirstOrDefaultAsync(r => r.request_id == requestId);

            if (request == null)
                return ServiceResult.Fail("Request not found");

            var hasPendingItems = request.RequestItems
                .Any(i =>
                    i.item_status != "COMPLETE" &&
                    i.item_status != "PARTIAL");

            if (hasPendingItems)
                return ServiceResult.Fail("Cannot close request. Items still pending.");

            var hasActiveDeliveries = await dbContext.Deliveries
                .AnyAsync(d =>
                    d.request_id == requestId &&
                    d.delivery_status != "COMPLETED");

            if (hasActiveDeliveries)
                return ServiceResult.Fail("Cannot close request. Delivery still in progress.");

            var isPartial = request.RequestItems
                .Any(i => i.received_qty < i.requested_qty);

            request.request_status =
                isPartial
                    ? "CLOSED PARTIAL"
                    : "CLOSED";

            request.request_comment =
                isPartial
                    ? "Closed with partial fulfillment"
                    : null;

            await dbContext.SaveChangesAsync();

            return ServiceResult.Ok("Request closed");
        }
    }
}
