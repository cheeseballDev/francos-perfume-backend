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
                    ProductId = g.Key.product_id,
                    ProductName = g.Key.product_name,
                    ProductType = g.Key.product_type,
                    ProductGender = g.Key.product_gender,
                    ProductPrice = g.Key.product_price,
                    ProductImageUrl = g.Key.product_image_url,
                    ProductQty = g.Sum(x => x.quantity)
                };

            query = query.Where(x => x.ProductQty > 0);

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                query = query.Where(x =>
                    EF.Functions.Like(x.ProductName, $"%{filter.Search}%"));
            }

            if (!string.IsNullOrWhiteSpace(filter.ProductType))
            {
                query = query.Where(x =>
                    x.ProductType == filter.ProductType);
            }

            if (!string.IsNullOrWhiteSpace(filter.ProductGender))
            {
                query = query.Where(x =>
                    x.ProductGender == filter.ProductGender);
            }

            var totalProducts = await query.CountAsync();

            var totalProductsPages = (int)Math.Ceiling(
                totalProducts / (double)filter.PageSize);

            var data = await query
                .OrderBy(x => x.ProductId)
                .Skip((filter.PageCount - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                totalProducts,
                totalProductsPages,
                filter.PageCount,
                filter.PageSize,
                data
            });
        }
    }
}