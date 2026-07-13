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

            if (!string.IsNullOrWhiteSpace(filter.search))
            {
                query = query.Where(p =>
                    EF.Functions.Like(p.product_display_id, $"%{filter.search}%") ||
                    EF.Functions.Like(p.product_name, $"%{filter.search}%") ||
                    EF.Functions.Like(p.product_barcode, $"%{filter.search}%"));
            }

            if (!string.IsNullOrWhiteSpace(filter.product_type))
            {
                query = query.Where(p =>
                    p.product_type.ToLower() == filter.product_type.ToLower());
            }

            if (!string.IsNullOrWhiteSpace(filter.product_gender))
            {
                query = query.Where(p =>
                    p.product_gender.ToLower() == filter.product_gender.ToLower());
            }

            if (filter.fromDate.HasValue)
            {
                query = query.Where(p =>
                    p.product_date_created >= filter.fromDate.Value);
            }

            if (filter.toDate.HasValue)
            {
                query = query.Where(p =>
                    p.product_date_created <= filter.toDate.Value);
            }

            var totalProducts = await query.CountAsync();

            var totalProductsPages = (int)Math.Ceiling(
                totalProducts / (double)filter.pageSize);

            var allProducts = await query
                .OrderByDescending(p => p.product_date_created)
                .Skip((filter.page - 1) * filter.pageSize)
                .Take(filter.pageSize)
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
                product_id = p.product_id,
                product_display_id = p.product_display_id,
                product_name = p.product_name,
                product_type = p.product_type,
                product_gender = p.product_gender,
                product_barcode = p.product_barcode,
                product_date_created = p.product_date_created,
                product_description = p.product_description,
                product_price = p.product_price,
                product_image_url = p.product_image_url,
                total_stock = totalStock.GetValueOrDefault(p.product_id, 0)
            }).ToList();

            return ServiceResult.Ok(new
            {
                totalProducts,
                totalProductsPages,
                filter.page,
                filter.pageSize,
                data
            });
        }

        public async Task<ServiceResult> DisplayProductDetails(int id)
        {
            var displayProduct = await dbContext.Products
                .Where(i => i.product_id == id)
                .Select(i => new DisplayProductDTO
                {
                    product_id = i.product_id,
                    product_display_id = i.product_display_id,
                    product_name = i.product_name,
                    product_type = i.product_type,
                    product_gender = i.product_gender,
                    product_barcode = i.product_barcode,
                    product_date_created = i.product_date_created,
                    product_description = i.product_description,
                    product_price = i.product_price,
                    product_image_url = i.product_image_url
                })
                .FirstOrDefaultAsync();

            if (displayProduct == null)
                return ServiceResult.Fail("Product not found");

            return ServiceResult.Ok(displayProduct);
        }
    }
}