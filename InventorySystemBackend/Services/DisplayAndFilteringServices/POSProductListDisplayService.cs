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
                    on inv.ProductId equals batchItem.ProductId
                join batch in dbContext.InventoryBatch
                    on batchItem.BatchId equals batch.BatchId
                where inv.BranchId == Convert.ToInt32(claims.BranchId)
                      && batch.BranchId == Convert.ToInt32(claims.BranchId)
                      && (inv.Products == null || inv.Products.ProductStatus == null || inv.Products.ProductStatus.ToUpper() != "ARCHIVED")
                group batchItem by new
                {
                    inv.ProductId,
                    inv.Products.ProductName,
                    inv.Products.ProductType,
                    inv.Products.ProductGender,
                    inv.Products.ProductPrice,
                    inv.Products.ProductImageUrl,
                    inv.Products.ProductDisplayId,
                    inv.Products.ProductBarcode,
                    inv.Products.ProductDateCreated
                }
                into g
                select new POSItemDisplayDTO
                {
                    ProductId = g.Key.ProductId,
                    ProductName = g.Key.ProductName,
                    ProductType = g.Key.ProductType,
                    ProductGender = g.Key.ProductGender,
                    ProductPrice = g.Key.ProductPrice,
                    ProductImageUrl = g.Key.ProductImageUrl,
                    ProductQty = g.Sum(x => x.Quantity)
                };

            query = query.Where(x => x.ProductQty > 0);

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                query = query.Where(x =>
                    EF.Functions.ILike(x.ProductName, $"%{filter.Search}%"));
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
        public async Task<ServiceResult> POSFilters()
        {
            var productTypes = await dbContext.Products
                .Where(p => p.ProductStatus != "archived")
                .Select(p => p.ProductType)
                .Distinct()
                .ToListAsync();
            var productGenders = await dbContext.Products
                .Where(p => p.ProductStatus != "archived")
                .Select(p => p.ProductGender)
                .Distinct()
                .ToListAsync();
            return ServiceResult.Ok(new
            {
                ProductType = productTypes,
                ProductGender = productGenders
            });
        }
    }
}