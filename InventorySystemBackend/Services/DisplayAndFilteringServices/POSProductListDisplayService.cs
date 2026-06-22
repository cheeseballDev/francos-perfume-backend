using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.DTOs.POSDTOs;
using InventorySystemBackend.DTOs.ProductDTOs;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.DisplayAndFilteringServices
{
    public class POSProductListDisplayService
    {
        private readonly DatabaseContext dbContext;

        public POSProductListDisplayService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> DisplayProductsPOS(ProductFilterDTO filter, ClaimsGetter claims)
        {
            var query =
                from inv in dbContext.Inventories
                join batchItem in dbContext.InventoryBatchItems
                    on inv.product_id equals batchItem.product_id
                join batch in dbContext.InventoryBatch
                    on batchItem.batch_id equals batch.batch_id
                where inv.branch_id == Convert.ToInt32(claims.branchId)
                      && batch.branch_id == Convert.ToInt32(claims.branchId)
                      && inv.Products.product_status != "ARCHIVED"
                group batchItem by new
                {
                    inv.product_id,
                    inv.Products.product_name,
                    inv.Products.product_type,
                    inv.Products.product_gender,
                    inv.Products.product_price,
                    inv.Products.product_image_url,
                    inv.Products.product_display_id,
                    inv.Products.product_barcode,
                    inv.Products.product_date_created
                }
                into g
                select new POSItemDisplayDTO
                {
                    product_id = g.Key.product_id,
                    product_name = g.Key.product_name,
                    product_type = g.Key.product_type,
                    product_gender = g.Key.product_gender,
                    product_price = g.Key.product_price,
                    product_image_url = g.Key.product_image_url,
                    product_qty = g.Sum(x => x.quantity)
                };

            query = query.Where(x => x.product_qty > 0);

            if (!string.IsNullOrWhiteSpace(filter.search))
            {
                query = query.Where(x =>
                    EF.Functions.Like(x.product_name, $"%{filter.search}%"));
            }

            if (!string.IsNullOrWhiteSpace(filter.product_type))
            {
                query = query.Where(x =>
                    x.product_type == filter.product_type);
            }

            if (!string.IsNullOrWhiteSpace(filter.product_gender))
            {
                query = query.Where(x =>
                    x.product_gender == filter.product_gender);
            }

            var totalProducts = await query.CountAsync();

            var totalProductsPages = (int)Math.Ceiling(
                totalProducts / (double)filter.pageSize);

            var data = await query
                .OrderBy(x => x.product_id)
                .Skip((filter.page - 1) * filter.pageSize)
                .Take(filter.pageSize)
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                totalProducts,
                totalProductsPages,
                filter.page,
                filter.pageSize,
                data
            });
        }
    }
}