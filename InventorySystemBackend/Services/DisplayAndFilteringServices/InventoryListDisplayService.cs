using DocumentFormat.OpenXml.Spreadsheet;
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
            var branchId = int.Parse(claims.BranchId);
            var role = claims.Role;

            var query = dbContext.Inventories
                .Include(i => i.Branch)
                .Include(i => i.Products)
                .Where(i => i.ProductId == id && dbContext.InventoryBatchItems.Any(b => b.ProductId == i.ProductId && b.InventoryBatch.BranchId == i.BranchId));

            if (role.ToUpper() != "OWNER")
            {
                query = query.Where(i => i.BranchId == branchId);
            }

            var displayInventory = await query.Where(i => dbContext.InventoryBatchItems.Any(b => b.ProductId == i.ProductId && b.InventoryBatch.BranchId == i.BranchId && b.Quantity > 0))
                .Select(i => new DisplayInventoryDTO
                {
                    ProductId = i.ProductId,
                    BranchDisplayId = i.Branch.BranchDisplayId,
                    BranchName = i.Branch.BranchLocation,
                    ProductQuantity = dbContext.InventoryBatchItems
                        .Where(b => b.ProductId == i.ProductId && b.InventoryBatch.BranchId == i.BranchId)
                        .Sum(b => (int?)b.Quantity) ?? 0,
                    ProductBatchCount = dbContext.InventoryBatchItems
                        .Where(b => b.ProductId == i.ProductId && b.InventoryBatch.BranchId == i.BranchId && b.Quantity > 0)
                        .Count(),
                    ProductDisplayId = i.Products.ProductDisplayId,
                    ProductName = i.Products.ProductName,
                    ProductType = i.Products.ProductType,
                    ProductGender = i.Products.ProductGender,
                    ProductBarcode = i.Products.ProductBarcode,
                    ProductStatus = i.Products.ProductStatus,
                    ProductPrice = i.Products.ProductPrice,
                    ProductImageUrl = i.Products.ProductImageUrl,
                    ProductDateCreated = i.Products.ProductDateCreated
                }).FirstOrDefaultAsync();

            if (displayInventory == null)
                return ServiceResult.Fail("Inventory not found");

            return ServiceResult.Ok(displayInventory);
        }

        public async Task<ServiceResult> DisplayAllInventory(ProductFilterDTO filter, ClaimsGetter claims, CancellationToken cancellationToken = default)
        {
            var query = dbContext.Inventories
                .Include(i => i.Branch)
                .Include(i => i.Products)
                .Where(i => i.Products.ProductStatus == null || i.Products.ProductStatus.ToLower() != "archived")
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.StockStatus))
            {
                if (filter.StockStatus.ToUpper().Equals("SLOW MOVING"))
                {
                    query = query.Where(i => dbContext.InventoryBatchItems
                        .Any(b => b.ProductId == i.ProductId && b.InventoryBatch.BranchId == i.BranchId && b.InventoryBatch.ExpiryDate < FilipinoTime.TodayStartUtc));
                }

                if (filter.StockStatus.ToUpper().Equals("GOOD"))
                {
                    query = query.Where(i => dbContext.InventoryBatchItems
                        .Where(b => b.ProductId == i.ProductId && b.InventoryBatch.BranchId == i.BranchId)
                        .Sum(b => (int?)b.Quantity) >= 21);
                }

                if (filter.StockStatus.ToUpper().Equals("LOW"))
                {
                    query = query.Where(i => dbContext.InventoryBatchItems
                        .Where(b => b.ProductId == i.ProductId && b.InventoryBatch.BranchId == i.BranchId)
                        .Sum(b => (int?)b.Quantity) <= 20);
                }
            }

            var branchIdFilter = await dbContext.Branches
                .Where(b => b.BranchLocation == filter.Branch)
                .Select(b => b.BranchId)
                .FirstOrDefaultAsync();

            if (claims.Role.ToUpper() != "OWNER" && claims.Role.ToUpper() != "MANAGER")
            {
                query = query.Where(i => i.BranchId == Convert.ToInt32(claims.BranchId));
            }

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                query = query.Where(i =>
                    EF.Functions.ILike(i.Products.ProductDisplayId, $"%{filter.Search}%") ||
                    EF.Functions.ILike(i.Products.ProductName, $"%{filter.Search}%") ||
                    EF.Functions.ILike(i.Products.ProductBarcode, $"%{filter.Search}%"));
            }

            if (!string.IsNullOrWhiteSpace(filter.ProductType))
            {
                query = query.Where(i => i.Products.ProductType != null && i.Products.ProductType.ToLower() == filter.ProductType.ToLower());
            }

            if (!string.IsNullOrWhiteSpace(filter.ProductGender))
            {
                query = query.Where(i => i.Products.ProductGender != null && i.Products.ProductGender.ToLower() == filter.ProductGender.ToLower());
            }

            if (!string.IsNullOrWhiteSpace(filter.Branch))
            {
                query = query.Where(i => i.BranchId == branchIdFilter);
            }

            if (filter.FromDate.HasValue)
            {
                var fromDate = FilipinoTime.StartOfDayUtc(filter.FromDate.Value);

                query = query.Where(i => i.Products.ProductDateCreated >= fromDate);
            }

            if (filter.ToDate.HasValue)
            {
                var toDate = FilipinoTime.EndOfDayUtc(filter.ToDate.Value);

                query = query.Where(i => i.Products.ProductDateCreated <= toDate);
            }

            var orderedQuery = query
            .OrderByDescending(i => dbContext.InventoryBatchItems
                .Where(b => b.ProductId == i.ProductId && b.InventoryBatch.BranchId == i.BranchId)
                .Sum(b => (int?)b.Quantity) ?? 0)
            .ThenByDescending(i => i.ProductId);

            var totalInventories = await orderedQuery.CountAsync(cancellationToken);

            var totalInventoriesPages = (int)Math.Ceiling(
                totalInventories / (double)filter.PageSize);

            var pageData = await orderedQuery
                .Skip((filter.PageCount - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync(cancellationToken);

            var pageProductIds = pageData.Select(i => i.ProductId).Distinct().ToList();
            var pageBranchIds = pageData.Select(i => i.BranchId).Distinct().ToList();

            var totalStock = await dbContext.InventoryBatchItems
                .Where(b => pageProductIds.Contains(b.ProductId) && pageBranchIds.Contains(b.InventoryBatch.BranchId))
                .GroupBy(b => new { b.ProductId, b.InventoryBatch.BranchId })
                .Select(g => new
                {
                    g.Key.ProductId,
                    g.Key.BranchId,
                    Qty = g.Sum(x => (int?)x.Quantity) ?? 0
                })
                .ToDictionaryAsync(x => (x.ProductId, x.BranchId), x => x.Qty, cancellationToken);

            var data = pageData.Select(i =>
            {
                var qty = totalStock.GetValueOrDefault((i.ProductId, i.BranchId), 0);

                return new DisplayInventoryDTO
                {
                    ProductId = i.ProductId,
                    BranchId = i.BranchId,
                    BranchDisplayId = i.Branch.BranchDisplayId,
                    BranchName = i.Branch.BranchLocation,
                    ProductQuantity = qty,
                    ProductBatchCount = dbContext.InventoryBatchItems
                        .Where(b => b.ProductId == i.ProductId && b.InventoryBatch.BranchId == i.BranchId && b.Quantity > 0)
                        .Count(),
                    ProductDisplayId = i.Products.ProductDisplayId,
                    ProductName = i.Products.ProductName,
                    ProductType = i.Products.ProductType,
                    ProductGender = i.Products.ProductGender,
                    ProductBarcode = i.Products.ProductBarcode,
                    ProductStatus = i.Products.ProductStatus,
                    ProductPrice = i.Products.ProductPrice,
                    ProductImageUrl = i.Products.ProductImageUrl,
                    ProductDateCreated = i.Products.ProductDateCreated,
                    StockWarning = dbContext.InventoryBatchItems.Any(b => b.ProductId == i.ProductId && b.InventoryBatch.BranchId == i.BranchId && b.InventoryBatch.ExpiryDate < FilipinoTime.TodayStartUtc)
                        ? "Slow moving"
                        : qty < 21 ? "Low" : qty < 51 ? "Medium" : "Good"
                };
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

        public async Task<ServiceResult> SlowMovingInventoryList(int id)
        {
            var slowMovingInventory = await dbContext.InventoryBatchItems
                .Where(b => b.Quantity > 0 && b.InventoryBatch.ExpiryDate < FilipinoTime.TodayStartUtc && b.InventoryBatch.BranchId == id)
                .Include(b => b.InventoryBatch)
                .Include(b => b.Product)
                .Select(b => new DisplayInventoryDTO
                {
                    ProductId = b.ProductId,
                    BranchId = b.InventoryBatch.BranchId,
                    BranchDisplayId = b.InventoryBatch.Branch.BranchDisplayId,
                    BranchName = b.InventoryBatch.Branch.BranchLocation,
                    ProductQuantity = b.Quantity,
                    ProductBatchCount = dbContext.InventoryBatchItems
                        .Where(batchItem => batchItem.ProductId == b.ProductId && batchItem.InventoryBatch.BranchId == b.InventoryBatch.BranchId && batchItem.Quantity > 0)
                        .Count(),
                    ProductDisplayId = b.Product.ProductDisplayId,
                    ProductName = b.Product.ProductName,
                    ProductType = b.Product.ProductType,
                    ProductGender = b.Product.ProductGender,
                    ProductBarcode = b.Product.ProductBarcode,
                    ProductStatus = b.Product.ProductStatus,
                    ProductPrice = b.Product.ProductPrice,
                    ProductImageUrl = b.Product.ProductImageUrl,
                    ProductDateCreated = b.Product.ProductDateCreated,
                    StockWarning = "Slow moving"
                })
                .ToListAsync();
            if (slowMovingInventory.Count == 0)
                return ServiceResult.Fail("No slow moving inventory found.");
            return ServiceResult.Ok(slowMovingInventory);
        }

        public async Task<ServiceResult> InventoryFilters()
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
            var branch = await dbContext.Branches
                .Where(b => b.BranchLocation != "WAREHOUSE")
                .Select(b => b.BranchLocation)
                .ToListAsync();
            return ServiceResult.Ok(new
            {
                ProductType = productType,
                ProductGender = productGender,
                Branch = branch
            });
        }
    }
}