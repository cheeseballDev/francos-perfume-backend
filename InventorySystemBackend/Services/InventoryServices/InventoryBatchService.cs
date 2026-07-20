using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.InventoryDTOs;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.InventoryServices
{
    public class InventoryBatchService
    {
        private readonly DatabaseContext dbContext;

        public InventoryBatchService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> DisplayInventoryBatches(DisplayInventoryBatchDTO dto, ClaimsGetter claims)
        {
            var role = claims.Role;

            var batchQuery = dbContext.InventoryBatchItems
                .Include(b => b.InventoryBatch)
                .Where(b => b.ProductId == dto.ProductId);

            if (claims.Role.ToUpper() != "OWNER" && claims.Role.ToUpper() != "MANAGER")
            {
                batchQuery = batchQuery.Where(b => b.InventoryBatch.BranchId == Convert.ToInt32(claims.BranchId));
            } else
            {
                batchQuery = batchQuery.Where(b => b.InventoryBatch.BranchId == dto.BranchId);
            }

            var batches = await batchQuery
                .OrderByDescending(b => b.CreatedAt)
                .Select(b => new
                {
                    // currently not being used in frontend: batchitemid, productid, productname, branchlocation,
                    b.BatchId,
                    b.InventoryBatch.BatchDisplayId,
                    b.BatchItemId,
                    b.ProductId,
                    b.Product.ProductName,
                    b.InventoryBatch.BranchId,
                    b.InventoryBatch.Branch.BranchLocation,
                    b.Quantity,
                    b.CreatedAt,
                    b.InventoryBatch.ExpiryDate
                })
                .ToListAsync();

            var batchTotal = batches.Sum(b => b.Quantity);

            var inventoryTotal = await dbContext.InventoryBatchItems
                .Where(b => b.ProductId == dto.ProductId &&
                            (role == "OWNER" || b.InventoryBatch.BranchId == dto.BranchId))
                .SumAsync(b => (int?)b.Quantity) ?? 0;

            return ServiceResult.Ok(new
            {
                dto.ProductId,
                InventoryTotal = inventoryTotal,
                BatchTotal = batchTotal,
                Batches = batches
            });
            }
        }
}
