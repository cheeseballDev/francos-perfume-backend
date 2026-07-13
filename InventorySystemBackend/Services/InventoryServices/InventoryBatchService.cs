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
            var role = claims.role;

            var batchQuery = dbContext.InventoryBatchItems
                .Include(b => b.InventoryBatch)
                .Where(b => b.product_id == dto.product_id);

            if (!role.Equals("OWNER", StringComparison.OrdinalIgnoreCase))
            {
                batchQuery = batchQuery.Where(b => b.InventoryBatch.branch_id == Convert.ToInt32(claims.branchId));
            } else
            {
                batchQuery = batchQuery.Where(b => b.InventoryBatch.branch_id == dto.branch_id);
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
                .Where(b => b.product_id == dto.product_id &&
                            (role == "OWNER" || b.InventoryBatch.branch_id == dto.branch_id))
                .SumAsync(b => (int?)b.quantity) ?? 0;

            return ServiceResult.Ok(new
            {
                dto.product_id,
                inventory_total,
                batch_total,
                batches
            });
            }
        }
}
