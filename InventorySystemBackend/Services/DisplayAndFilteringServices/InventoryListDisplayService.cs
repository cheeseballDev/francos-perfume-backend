using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.DTOs.InventoryDTOs;
using InventorySystemBackend.DTOs.ProductDTOs;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.DisplayAndFilteringServices
{
    public class InventoryListDisplayService
    {
        private readonly DatabaseContext dbContext;

        public InventoryListDisplayService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> DisplayInventory(ProductFilterDTO filter, ClaimsGetter claims)
        {
            var query = dbContext.Inventories
                .Include(i => i.Branch)
                .Include(i => i.Products)
                .Where(i => i.Products.product_status != "archived" || i.Products.product_status == null)
                .AsQueryable();

            if (claims.role != "OWNER")
            {
                query = query.Where(i => i.branch_id == Convert.ToInt32(claims.branchId));
            }

            if (!string.IsNullOrWhiteSpace(filter.search))
            {               
                query = query.Where(i =>
                    EF.Functions.Like(i.Products.product_display_id, $"%{filter.search}%") ||
                    EF.Functions.Like(i.Products.product_name, $"%{filter.search}%") ||
                    EF.Functions.Like(i.Products.product_barcode, $"%{filter.search}%"));
            }

            if (!string.IsNullOrWhiteSpace(filter.product_type))
            {
                query = query.Where(i => i.Products.product_type == filter.product_type);
            }

            if (!string.IsNullOrWhiteSpace(filter.product_gender))
            {
                query = query.Where(i => i.Products.product_gender == filter.product_gender);
            }

            if (filter.branch.HasValue)
            {
                query = query.Where(i => i.branch_id == filter.branch.Value);
            }

            if (filter.fromDate.HasValue)
            {
                query = query.Where(i => i.Products.product_date_created >= filter.fromDate.Value);
            }

            if (filter.toDate.HasValue)
            {
                query = query.Where(i => i.Products.product_date_created <= filter.toDate.Value);
            }

            var totalInventories = await query.CountAsync();

            var totalInventoriesPages = (int)Math.Ceiling(
                totalInventories / (double)filter.pageSize);

            var pageData = await query
                .OrderByDescending(i => i.Products.product_date_created)
                .Skip((filter.page - 1) * filter.pageSize)
                .Take(filter.pageSize)
                .ToListAsync();

            var totalStock = await dbContext.InventoryBatchItems
                .GroupBy(x => new
                {
                    x.product_id,
                    x.InventoryBatch.branch_id
                })
                .Select(g => new
                {
                    g.Key.product_id,
                    g.Key.branch_id,
                    qty = g.Sum(x => x.quantity)
                })
                .ToDictionaryAsync(
                    x => (x.product_id, x.branch_id),
                    x => x.qty);

            var data = pageData.Select(i => new DisplayInventoryDTO
            {
                product_id = i.product_id,
                branch_display_id = i.Branch.branch_display_id,
                branch_name = i.Branch.branch_location,
                product_qty = totalStock.GetValueOrDefault((i.product_id, i.branch_id), 0),
                product_display_id = i.Products.product_display_id,
                product_name = i.Products.product_name,
                product_type = i.Products.product_type,
                product_gender = i.Products.product_gender,
                product_barcode = i.Products.product_barcode,
                product_status = i.Products.product_status,
                product_price = i.Products.product_price,
                product_image_url = i.Products.product_image_url,
                product_date_created = i.Products.product_date_created
            }).ToList();

            return ServiceResult.Ok(new
            {
                totalInventories,
                totalInventoriesPages,
                filter.page,
                filter.pageSize,
                data
            });
        }
    }
}
