using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.DeliveryDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Models.Entities;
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

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                query = query.Where(d =>
                    EF.Functions.Like(d.delivery_display_id, $"%{filter.Search}%") ||
                    EF.Functions.Like(d.Product.product_name, $"%{filter.Search}%") ||
                    EF.Functions.Like(d.delivery_status, $"%{filter.Search}%"));
            }

            if (filter.FromDate.HasValue)
            {
                query = query.Where(d =>
                    d.created_at >= filter.FromDate.Value);
            }

            if (filter.ToDate.HasValue)
            {
                query = query.Where(d =>
                    d.created_at <= filter.ToDate.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.FromBranch))
            {
                query = query.Where(d => d.from_branch == filter.FromBranch);
            }

            if (!string.IsNullOrWhiteSpace(filter.ToBranch))
            {
                query = query.Where(d => d.to_branch == filter.ToBranch);
            }

            if (!string.IsNullOrWhiteSpace(filter.Status))
            {
                query = query.Where(d => d.delivery_status == filter.Status);
            }

            if (!string.IsNullOrWhiteSpace(filter.Direction))
            {
                if (filter.Direction == "INBOUND")
                {
                    query = query.Where(d => d.to_branch_id == Convert.ToInt32(claims.branchId));
                }
                else if (filter.Direction == "OUTBOUND")
                {
                    query = query.Where(d => d.from_branch_id == Convert.ToInt32(claims.branchId));
                }
            }

            var totalDeliveries = await query.CountAsync();

            var totalDeliveryPages = (int)Math.Ceiling(
                totalDeliveries / (double)filter.PageSize);

            var data = await query
                .OrderByDescending(d => d.created_at)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(d => new DisplayDeliveryDTO
                {
                    DeliveryId = d.delivery_id,
                    DeliveryDisplayId = d.delivery_display_id,
                    Direction = d.from_branch_id == Convert.ToInt32(claims.branchId) ? "OUTBOUND" : "INBOUND",
                    DeliveryStatus = d.delivery_status,
                    FromBranchName = d.from_branch,
                    ToBranchName = d.to_branch,
                    CreatedAt = d.created_at,
                    ItemCount = d.DeliveryItems.Count,
                    Items = d.DeliveryItems
                    .Select(i => new DeliveryItemDTO
                    {
                        DeliveryItemId = i.delivery_item_id,
                        ProductId = i.product_id,
                        ProductName = i.Product.product_name,
                        Quantity = i.quantity,
                        Status = i.status
                    })
                    .ToList()
                })
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                totalDeliveries,
                totalDeliveryPages,
                filter.Page,
                filter.PageSize,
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
                DeliveryId = delivery.delivery_id,
                DeliveryDisplayId = delivery.delivery_display_id,
                DeliveryStatus = delivery.delivery_status,
                Direction = delivery.from_branch_id == Convert.ToInt32(claims.branchId) ? "OUTBOUND" : "INBOUND",
                FromBranchName = delivery.from_branch,
                ToBranchName = delivery.to_branch,
                CreatedAt = delivery.created_at,
                Items = delivery.DeliveryItems
                    .Select(i => new DeliveryItemDTO
                    {
                        DeliveryItemId = i.delivery_item_id,
                        ProductId = i.product_id,
                        ProductName = i.Product.product_name,
                        Quantity = i.quantity,
                        Status = i.status
                    })
                    .ToList()
            };
            return ServiceResult.Ok(result);
        }
    }
}
