using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.DeliveryDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using Microsoft.EntityFrameworkCore;
namespace InventorySystemBackend.Services.DisplayAndFilteringServices
{
    public class DeliveryListDisplayService
    {
        private readonly DatabaseContext dbContext;
        public DeliveryListDisplayService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> DisplayDeliveries(DeliveryFilterDTO filter, ClaimsGetter claims)
        {
            var query = dbContext.Deliveries.AsQueryable();
            if (claims.role != "owner")
            {
                query = query.Where(d =>
                    d.from_branch_id == Convert.ToInt32(claims.branchId) ||
                    d.to_branch_id == Convert.ToInt32(claims.branchId));
            }
            if (!string.IsNullOrWhiteSpace(filter.search))
            {
                query = query.Where(d =>
                    EF.Functions.Like(d.delivery_display_id, $"%{filter.search}%") ||
                    EF.Functions.Like(d.Product.product_name, $"%{filter.search}%") ||
                    EF.Functions.Like(d.delivery_status, $"%{filter.search}%"));
            }
            if (filter.fromDate.HasValue)
            {
                query = query.Where(d =>
                    d.created_at >= filter.fromDate.Value);
            }
            if (filter.toDate.HasValue)
            {
                query = query.Where(d =>
                    d.created_at <= filter.toDate.Value);
            }
            if(!string.IsNullOrWhiteSpace(filter.fromBranch))
            {
                query = query.Where(d => d.from_branch == filter.fromBranch);
            }
            if(!string.IsNullOrWhiteSpace(filter.toBranch))
            {
                query = query.Where(d => d.to_branch == filter.toBranch);
            }
            if(!string.IsNullOrWhiteSpace(filter.status))
            {
                query = query.Where(d => d.delivery_status == filter.status);
            }
            if (!string.IsNullOrWhiteSpace(filter.direction))
            {
                if (filter.direction == "INBOUND")
                {
                    query = query.Where(d => d.to_branch_id == Convert.ToInt32(claims.branchId));
                }
                else if (filter.direction == "OUTBOUND")
                {
                    query = query.Where(d => d.from_branch_id == Convert.ToInt32(claims.branchId));
                }
            }

            var totalDeliveries = await query.CountAsync();
            var totalDeliveryPages = (int)Math.Ceiling(
                totalDeliveries / (double)filter.pageSize);
            var data = await query
                .OrderByDescending(d => d.created_at)
                .Skip((filter.page - 1) * filter.pageSize)
                .Take(filter.pageSize)
                .Select(d => new DisplayDeliveryDTO
                {
                    delivery_id = d.delivery_id,
                    delivery_display_id = d.delivery_display_id,
                    direction = d.from_branch_id == Convert.ToInt32(claims.branchId) ? "OUTBOUND" : "INBOUND",
                    delivery_status = d.delivery_status,
                    from_branch_name = d.from_branch,
                    to_branch_name = d.to_branch,
                    created_at = d.created_at,
                    item_count = d.DeliveryItems.Count
                })
                .ToListAsync();
            return ServiceResult.Ok(new
            {
                totalDeliveries,
                totalDeliveryPages,
                filter.page,
                filter.pageSize,
                data       
            });
        }
        public async Task<ServiceResult> DisplayDeliveryDetails(int deliveryId, ClaimsGetter claims)
        {
            var delivery = await dbContext.Deliveries
                .Include(d => d.DeliveryItems)
                    .ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(d => d.delivery_id == deliveryId);
            if (delivery == null)
                return ServiceResult.Fail("Delivery not found");
            var result = new DisplayDeliveryDetailsDTO
            {
                delivery_id = delivery.delivery_id,
                delivery_display_id = delivery.delivery_display_id,
                delivery_status = delivery.delivery_status,
                direction = delivery.from_branch_id == Convert.ToInt32(claims.branchId) ? "OUTBOUND" : "INBOUND",
                from_branch_name = delivery.from_branch,
                to_branch_name = delivery.to_branch,
                created_at = delivery.created_at,
                items = delivery.DeliveryItems
                    .Select(i => new DeliveryItemDTO
                    {
                        delivery_item_id = i.delivery_item_id,
                        product_id = i.product_id,
                        product_name = i.Product.product_name,
                        quantity = i.quantity,
                        status = i.status
                    })
                    .ToList()
            };
            return ServiceResult.Ok(result);
        }
    }
}
