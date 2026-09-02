using InventorySystemBackend.Data;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services
{
    public class KPISerivces
    {
        private readonly DatabaseContext dbContext;

        public KPISerivces(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> GetLowStockKPI(ClaimsGetter claims)
        {
            var query = dbContext.Inventories
                .AsQueryable();

            if (claims.Role.ToUpper() != "OWNER")
            {
                var branchId = int.Parse(claims.BranchId);
                query = query.Where(i => i.BranchId == branchId);
            }

            var lowStockProducts = await query
                .CountAsync(i =>
                    (dbContext.InventoryBatchItems
                        .Where(b =>
                            b.ProductId == i.ProductId &&
                            b.InventoryBatch.BranchId == i.BranchId)
                        .Sum(b => (int?)b.Quantity) ?? 0) < 4
                );

            return ServiceResult.Ok(new
            {
                lowStockProducts
            });
        }
    }
}

