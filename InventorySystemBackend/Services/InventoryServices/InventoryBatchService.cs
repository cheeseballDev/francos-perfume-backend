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
                .Where(b => b.product_id == dto.ProductId);

            if (claims.role.ToUpper() != "OWNER" && claims.role.ToUpper() != "MANAGER")
            {
                batchQuery = batchQuery.Where(b => b.InventoryBatch.branch_id == Convert.ToInt32(claims.branchId));
            } else
            {
                batchQuery = batchQuery.Where(b => b.InventoryBatch.branch_id == dto.BranchId);
            }

            var batches = await batchQuery
                .OrderByDescending(b => b.created_at)
                .Select(b => new
                {
                    // currently not being used in frontend: batchitemid, productid, productname, branchlocation,
                    BatchId = b.batch_id,
                    BatchDisplayId = b.InventoryBatch.batch_display_id,
                    BatchItemId = b.batch_item_id,
                    ProductId = b.product_id,
                    ProductName = b.Product.product_name,
                    BranchId = b.InventoryBatch.branch_id,
                    BranchLocation = b.InventoryBatch.Branch.branch_location,
                    Quantity = b.quantity,
                    CreatedAt = b.created_at,
                    ExpiryDate = b.InventoryBatch.expiry_date
                })
                .ToListAsync();

            var batchTotal = batches.Sum(b => b.Quantity);

            var inventoryTotal = await dbContext.InventoryBatchItems
                .Where(b => b.product_id == dto.ProductId &&
                            (role == "OWNER" || b.InventoryBatch.branch_id == dto.BranchId))
                .SumAsync(b => (int?)b.quantity) ?? 0;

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
