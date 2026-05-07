using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.DeliveryDTOs;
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
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var request = await dbContext.Requests
                    .Include(r => r.RequestItems)
                    .Include(r => r.FromBranch)
                    .Include(r => r.ToBranch)
                    .FirstOrDefaultAsync(r => r.request_id == requestId);

                if (request == null)
                    return ServiceResult.Fail("Request not found");

                if (request.request_status != "APPROVED")
                    return ServiceResult.Fail("Request is not approved");

                var existingDelivery = await dbContext.Deliveries
                    .AnyAsync(d => d.request_id == requestId);

                if (existingDelivery)
                    return ServiceResult.Fail("Delivery already exists for this request");

                var currentBranchId = int.Parse(claims.branchId);

                var delivery = new Delivery
                {
                    request_id = request.request_id,
                    from_branch_id = request.from_branch_id,
                    to_branch_id = request.to_branch_id,

                    from_branch_name = request.from_branch_name,
                    to_branch_name = request.to_branch_name,

                    request_message = request.request_message,

                    delivery_direction =
                        request.from_branch_id == currentBranchId
                            ? "OUTBOUND"
                            : "INBOUND",

                    delivery_status = "PENDING DISPATCH",
                    created_at = DateTime.UtcNow
                };

                dbContext.Deliveries.Add(delivery);
                await dbContext.SaveChangesAsync();

                foreach (var item in request.RequestItems)
                {
                    dbContext.DeliveryItems.Add(new DeliveryItems
                    {
                        delivery_id = delivery.delivery_id,
                        product_id = item.product_id,
                        quantity = item.requested_qty,
                        status = "PENDING"
                    });

                    item.item_status = "IN TRANSIT";
                }

                request.request_status = "FOR DISPATCH";

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    employee_display_id = claims.employeeDisplayId,
                    branch_display_id = claims.branchDisplayId,
                    log_action = $"Created Delivery ({delivery.delivery_display_id})",
                    log_module = "Delivery",
                    log_timestamp = DateTime.UtcNow
                });

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return ServiceResult.Ok(new
                {
                    delivery.delivery_id,
                    delivery.delivery_display_id,
                    delivery.delivery_status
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