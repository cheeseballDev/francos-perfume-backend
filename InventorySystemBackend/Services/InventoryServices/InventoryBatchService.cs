using InventorySystemBackend.Data;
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

        public async Task<ServiceResult> DisplayInventoryBatches(int productId, ClaimsGetter claims)
        {
            var branchId = int.Parse(claims.branchId);
            var role = claims.role;

            var batchQuery = dbContext.InventoryBatchItems
                .Include(b => b.InventoryBatch)
                .Where(b => b.product_id == productId);

            if (role != "OWNER")
            {
                batchQuery = batchQuery.Where(b => b.InventoryBatch.branch_id == branchId);
            }

            var batches = await batchQuery
                .OrderByDescending(b => b.created_at)
                .Select(b => new
                {
                    b.batch_id,
                    b.batch_item_id,
                    b.product_id,
                    b.Product.product_name,
                    b.InventoryBatch.branch_id,
                    b.InventoryBatch.Branch.branch_location,
                    b.quantity,
                    b.created_at
                })
                .ToListAsync();

            if (!batches.Any())
                return ServiceResult.Fail("No batches found for this product");

            var batch_total = batches.Sum(b => b.quantity);

            var inventory_total = await dbContext.InventoryBatchItems
                .Where(b => b.product_id == productId &&
                            (role == "OWNER" || b.InventoryBatch.branch_id == branchId))
                .SumAsync(b => (int?)b.quantity) ?? 0;

            return ServiceResult.Ok(new
            {
                product_id = productId,
                inventory_total,
                batch_total,
                batches
            });
            }
        }
}
