using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.DeliveryDTOs;
using InventorySystemBackend.DTOs.RequestDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.DeliveryServices
{
    public class CreateFromRequestService
    {
        private readonly DatabaseContext dbContext;

        public CreateFromRequestService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> CreateFromRequestAsync(int requestId, ClaimsGetter claims)
        {
            try
            {
                var request = await dbContext.Requests
                    .Include(r => r.RequestItems)
                    .Include(r => r.RequestApprovals)
                    .Include(r => r.FromBranch)
                    .Include(r => r.ToBranch)
                    .FirstOrDefaultAsync(r => r.RequestId == requestId);


                if (request == null)
                    return ServiceResult.Fail("Request not found");

                var allApproved = await dbContext.RequestApprovals
                    .Where(a =>
                        a.RequestId == requestId &&
                        a.Stage != "DISPATCH" &&
                        a.Stage != "TRANSIT")
                    .AllAsync(a => a.Status == "APPROVED" || a.Status == "BYPASSED");

                if (!allApproved)
                    return ServiceResult.Fail("Request is not fully approved");


                var existingDelivery = await dbContext.Deliveries
                    .AnyAsync(d => d.RequestId == requestId);

                if (existingDelivery)
                    return ServiceResult.Fail("Delivery already exists for this request");

                var deliveryItems = request.RequestItems
                    .Where(i =>
                        i.ItemStatus != "REJECTED" &&
                        i.ItemStatus != "CANCELLED" &&
                        i.RequestedQty > 0)
                    .ToList();

                if (!deliveryItems.Any())
                    return ServiceResult.Fail("No items available for delivery");

                var delivery = new Delivery
                {
                    RequestId = request.RequestId,
                    FromBranchId = request.FromBranchId,
                    ToBranchId = request.ToBranchId,
                    FromBranch = request.FromBranchName,
                    ToBranch = request.ToBranchName,
                    RequestMessage = request.RequestMessage,
                    DeliveryStatus = "PENDING DISPATCH",
                    CreatedAt = DateTime.UtcNow
                };

                dbContext.Deliveries.Add(delivery);
                await dbContext.SaveChangesAsync();

                foreach (var item in request.RequestItems)
                {
                    dbContext.DeliveryItems.Add(new DeliveryItems
                    {
                        DeliveryId = delivery.DeliveryId,
                        ProductId = item.ProductId,
                        Quantity = item.RequestedQty,
                        Status = "PENDING"
                    });

                    item.ItemStatus = "ASSIGNED TO DELIVERY";
                }

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    EmployeeDisplayId = claims.EmployeeDisplayId,
                    EmployeeName = claims.EmployeeName,
                    BranchLocation = claims.BranchLocation,
                    LogAction = $"Created Delivery ({delivery.DeliveryDisplayId})",
                    LogModule = "Delivery",
                    LogTimestamp = DateTime.UtcNow
                });

                await dbContext.SaveChangesAsync();

                return ServiceResult.Ok(new CreateDeliveryResultDTO
                {
                    DeliveryId = delivery.DeliveryId
                });
            }
            catch (Exception ex)
            {
                return ServiceResult.Fail($"EXCEPTION: {ex}\n\nINNER: {ex.InnerException?.Message}");
            }
        }
    }
}