using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.DTOs.ProductDTOs;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.DisplayAndFilteringServices
{
    public class ProductListDisplayService
    {
        private readonly DatabaseContext dbContext;

        public ProductListDisplayService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> DisplayProducts(ProductFilterDTO filter)
        {
            var query = dbContext.Products
                .Where(p =>
                    p.ProductStatus == null ||
                    p.ProductStatus.ToLower() != "archived")
                .AsQueryable();

            var stockQuery = dbContext.InventoryBatchItems.AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.Branch.ToUpper()))
            {
                stockQuery = stockQuery.Where(b => b.InventoryBatch.Branch.BranchLocation == filter.Branch);
            }

            var totalStock = await stockQuery
                .GroupBy(b => b.ProductId)
                .Select(g => new
                {
                    ProductId = g.Key,
                    Quantity = g.Sum(b => b.Quantity)
                })
                .ToDictionaryAsync(
                    x => x.ProductId,
                    x => x.Quantity);

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                query = query.Where(p =>
                    EF.Functions.ILike(p.ProductDisplayId, $"%{filter.Search}%") ||
                    EF.Functions.ILike(p.ProductName, $"%{filter.Search}%") ||
                    EF.Functions.ILike(p.ProductBarcode, $"%{filter.Search}%"));
            }

            if (!string.IsNullOrWhiteSpace(filter.ProductType))
            {
                query = query.Where(p =>
                    p.ProductType != null && p.ProductType.ToLower() == filter.ProductType.ToLower());
            }

            if (!string.IsNullOrWhiteSpace(filter.ProductGender))
            {
                query = query.Where(p =>
                    p.ProductGender != null && p.ProductGender.ToLower() == filter.ProductGender.ToLower());
            }

            if (filter.FromDate.HasValue)
            {
                var fromDate = DateTime.SpecifyKind(filter.FromDate.Value, DateTimeKind.Utc);

                query = query.Where(p => p.ProductDateCreated >= fromDate);
            }

            if (filter.ToDate.HasValue)
            {
                var toDate = DateTime.SpecifyKind(filter.ToDate.Value, DateTimeKind.Utc);

                query = query.Where(p => p.ProductDateCreated <= toDate);
            }

            var totalProducts = await query.CountAsync();

            var totalProductsPages = (int)Math.Ceiling(
                totalProducts / (double)filter.PageSize);

            var allProducts = await query
                .OrderByDescending(p => p.ProductDateCreated)
                .Skip((filter.PageCount - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            var data = allProducts.Select(p => new DisplayProductDTO
            {
                ProductId = p.ProductId,
                ProductDisplayId = p.ProductDisplayId,
                ProductName = p.ProductName,
                ProductType = p.ProductType,
                ProductGender = p.ProductGender,
                ProductBarcode = p.ProductBarcode,
                ProductDateCreated = p.ProductDateCreated,
                ProductDescription = p.ProductDescription,
                ProductPrice = p.ProductPrice,
                ProductImageUrl = p.ProductImageUrl,
                TotalStock = totalStock.GetValueOrDefault(p.ProductId, 0)
            }).ToList();

            return ServiceResult.Ok(new
            {
                totalProducts,
                totalProductsPages,
                filter.PageCount,
                filter.PageSize,
                data
            });
        }

        public async Task<ServiceResult> DisplayProductDetails(int id)
        {
            var displayProduct = await dbContext.Products
                .Where(i => i.ProductId == id)
                .Select(i => new DisplayProductDTO
                {
                    ProductId = i.ProductId,
                    ProductDisplayId = i.ProductDisplayId,
                    ProductName = i.ProductName,
                    ProductType = i.ProductType,
                    ProductGender = i.ProductGender,
                    ProductBarcode = i.ProductBarcode,
                    ProductDateCreated = i.ProductDateCreated,
                    ProductDescription = i.ProductDescription,
                    ProductPrice = i.ProductPrice,
                    ProductImageUrl = i.ProductImageUrl
                })
                .FirstOrDefaultAsync();

            if (displayProduct == null)
                return ServiceResult.Fail("Product not found");

            return ServiceResult.Ok(displayProduct);
        }

        public async Task<ServiceResult> ProductFilters()
        {
            var productType = await dbContext.Products
                .Where(p => p.ProductType != null)
                .Select(p => p.ProductType)
                .Distinct()
                .ToListAsync();
            var productGender = await dbContext.Products
                .Where(p => p.ProductGender != null)
                .Select(p => p.ProductGender)
                .Distinct()
                .ToListAsync();
            return ServiceResult.Ok(new
            {
                ProductType = productType,
                ProductGender = productGender,
            });
        }
    }
}