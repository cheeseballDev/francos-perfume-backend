using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.DTOs.InventoryDTOs;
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

        public async Task<ServiceResult> DisplayInventoryItemDetails(int id, ClaimsGetter claims)
        {
            var branchId = int.Parse(claims.branchId);
            var role = claims.role;

            var query = dbContext.Inventories
                .Include(i => i.Branch)
                .Include(i => i.Products)
                .Where(i => i.product_id == id);

            if (role.ToUpper() != "OWNER")
            {
                query = query.Where(i => i.branch_id == branchId);
            }

            var displayInventory = await query.Select(i => new DisplayInventoryDTO
            {
                ProductId = i.product_id,
                BranchDisplayId = i.Branch.branch_display_id,
                BranchName = i.Branch.branch_location,
                ProductQuantity = dbContext.InventoryBatchItems
                    .Where(b => b.product_id == i.product_id && b.InventoryBatch.branch_id == i.branch_id)
                    .Sum(b => (int?)b.quantity) ?? 0,
                ProductBatchCount = dbContext.InventoryBatchItems
                    .Where(b => b.product_id == i.product_id && b.InventoryBatch.branch_id == i.branch_id)
                    .Count(),
                ProductDisplayId = i.Products.product_display_id,
                ProductName = i.Products.product_name,
                ProductType = i.Products.product_type,
                ProductGender = i.Products.product_gender,
                ProductBarcode = i.Products.product_barcode,
                ProductStatus = i.Products.product_status,
                ProductPrice = i.Products.product_price,
                ProductImageUrl = i.Products.product_image_url,
                ProductDateCreated = i.Products.product_date_created
            }).FirstOrDefaultAsync();

            if (displayInventory == null)
                return ServiceResult.Fail("Inventory not found");

            return ServiceResult.Ok(displayInventory);
        }

        public async Task<ServiceResult> DisplayAllInventory(ProductFilterDTO filter, ClaimsGetter claims)
        {
            var query = dbContext.Inventories
                .Include(i => i.Branch)
                .Include(i => i.Products)
                .Where(i => i.Products.product_status.ToLower() != "archived" || i.Products.product_status == null)
                .AsQueryable();

            if (claims.role.ToUpper() != "OWNER" && claims.role.ToUpper() != "MANAGER")
            {
                query = query.Where(i => i.branch_id == Convert.ToInt32(claims.branchId));
            }

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {               
                query = query.Where(i =>
                    EF.Functions.Like(i.Products.product_display_id, $"%{filter.Search}%") ||
                    EF.Functions.Like(i.Products.product_name, $"%{filter.Search}%") ||
                    EF.Functions.Like(i.Products.product_barcode, $"%{filter.Search}%"));
            }

            if (!string.IsNullOrWhiteSpace(filter.ProductType))
            {
                query = query.Where(i => i.Products.product_type.ToLower() == filter.ProductType.ToLower());
            }

            if (!string.IsNullOrWhiteSpace(filter.ProductGender))
            {
                query = query.Where(i => i.Products.product_gender.ToLower() == filter.ProductGender.ToLower());
            }

            if (filter.Branch.HasValue)
            {
                query = query.Where(i => i.branch_id == filter.Branch.Value);
            }

            if (filter.FromDate.HasValue)
            {
                query = query.Where(i => i.Products.product_date_created >= filter.FromDate.Value);
            }

            if (filter.ToDate.HasValue)
            {
                query = query.Where(i => i.Products.product_date_created <= filter.ToDate.Value);
            }

            var totalInventories = await query.CountAsync();

            var totalInventoriesPages = (int)Math.Ceiling(
                totalInventories / (double)filter.PageSize);

            var PageData = await query
                .OrderByDescending(i => i.Products.product_date_created)
                .Skip((filter.PageCount - 1) * filter.PageSize)
                .Take(filter.PageSize)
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

            var data = PageData.Select(i => new DisplayInventoryDTO
            {
                ProductId = i.product_id,
                BranchId = i.branch_id,
                BranchDisplayId = i.Branch.branch_display_id,
                BranchName = i.Branch.branch_location,
                ProductQuantity = totalStock.GetValueOrDefault((i.product_id, i.branch_id), 0),
                ProductBatchCount = dbContext.InventoryBatchItems
                    .Where(b => b.product_id == i.product_id && b.InventoryBatch.branch_id == i.branch_id)
                    .Count(),
                ProductDisplayId = i.Products.product_display_id,
                ProductName = i.Products.product_name,
                ProductType = i.Products.product_type,
                ProductGender = i.Products.product_gender,
                ProductBarcode = i.Products.product_barcode,
                ProductStatus = i.Products.product_status,
                ProductPrice = i.Products.product_price,
                ProductImageUrl = i.Products.product_image_url,
                ProductDateCreated = i.Products.product_date_created
            }).ToList();

            if (data.Count == 0)
                return ServiceResult.Fail("No results found for the given filter criteria.");

            return ServiceResult.Ok(new
            {
                TotalInventories = totalInventories,
                TotalInventoriesPages = totalInventoriesPages,
                filter.PageCount,
                filter.PageSize,
                Data = data
            });
        }
    }
}
