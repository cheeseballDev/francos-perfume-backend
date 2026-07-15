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
                    p.product_status.ToLower() != "archived" ||
                    p.product_status == null)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                query = query.Where(p =>
                    EF.Functions.Like(p.product_display_id, $"%{filter.Search}%") ||
                    EF.Functions.Like(p.product_name, $"%{filter.Search}%") ||
                    EF.Functions.Like(p.product_barcode, $"%{filter.Search}%"));
            }

            if (!string.IsNullOrWhiteSpace(filter.ProductType))
            {
                query = query.Where(p =>
                    p.product_type.ToLower() == filter.ProductType.ToLower());
            }

            if (!string.IsNullOrWhiteSpace(filter.ProductGender))
            {
                query = query.Where(p =>
                    p.product_gender.ToLower() == filter.ProductGender.ToLower());
            }

            if (filter.FromDate.HasValue)
            {
                query = query.Where(p =>
                    p.product_date_created >= filter.FromDate.Value);
            }

            if (filter.ToDate.HasValue)
            {
                query = query.Where(p =>
                    p.product_date_created <= filter.ToDate.Value);
            }

            var totalProducts = await query.CountAsync();

            var totalProductsPages = (int)Math.Ceiling(
                totalProducts / (double)filter.PageSize);

            var allProducts = await query
                .OrderByDescending(p => p.product_date_created)
                .Skip((filter.PageCount - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            var totalStock = await dbContext.InventoryBatchItems
                .GroupBy(i => i.product_id)
                .Select(g => new
                {
                    product_id = g.Key,
                    stock = g.Sum(x => x.quantity)
                })
                .ToDictionaryAsync(
                    x => x.product_id,
                    x => x.stock);

            var data = allProducts.Select(p => new DisplayProductDTO
            {
                ProductId = p.product_id,
                ProductDisplayId = p.product_display_id,
                ProductName = p.product_name,
                ProductType = p.product_type,
                ProductGender = p.product_gender,
                ProductBarcode = p.product_barcode,
                ProductDateCreated = p.product_date_created,
                ProductDescription = p.product_description,
                ProductPrice = p.product_price,
                ProductImageUrl = p.product_image_url,
                TotalStock = totalStock.GetValueOrDefault(p.product_id, 0)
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
                .Where(i => i.product_id == id)
                .Select(i => new DisplayProductDTO
                {
                    ProductId = i.product_id,
                    ProductDisplayId = i.product_display_id,
                    ProductName = i.product_name,
                    ProductType = i.product_type,
                    ProductGender = i.product_gender,
                    ProductBarcode = i.product_barcode,
                    ProductDateCreated = i.product_date_created,
                    ProductDescription = i.product_description,
                    ProductPrice = i.product_price,
                    ProductImageUrl = i.product_image_url
                })
                .FirstOrDefaultAsync();

            if (displayProduct == null)
                return ServiceResult.Fail("Product not found");

            return ServiceResult.Ok(displayProduct);
        }
    }
}