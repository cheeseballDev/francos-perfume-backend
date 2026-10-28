using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.TransactionDTOs;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.TransactionServices
{
    public class TransactionAnalyzationService
    {
        private readonly DatabaseContext dbContext;

        public TransactionAnalyzationService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> CompareBranchesAsync(BranchTransactionQuery dto, ClaimsGetter claims)
        {
            if (claims.Role.ToUpper() != "OWNER")
            {
                return ServiceResult.Fail("Only owner can compare branches");
            }

            var query = dbContext.SalesOrders
                .Include(so => so.Items)
                .AsQueryable();

            if (dto.BranchIds != null && dto.BranchIds.Any())
            {
                query = query.Where(so => dto.BranchIds.Contains(so.BranchId));
            }

            if (dto.FromDate.HasValue)
            {
                var fromDate = FilipinoTime.StartOfDayUtc(dto.FromDate.Value);

                query = query.Where(i => i.SalesTimestamp >= fromDate);
            }
                
            if (dto.ToDate.HasValue)
            {
                var toDate = FilipinoTime.EndOfDayUtc(dto.ToDate.Value);

                query = query.Where(i => i.SalesTimestamp <= toDate);
            }

            var branches = await dbContext.Branches
                .Where(b => b.BranchLocation != "WAREHOUSE")
                .ToListAsync();

            var branchData = await query
                .GroupBy(so => so.BranchId)
                .Select(g => new
                {
                    BranchId = g.Key,
                    TotalRevenue = g.Sum(so => so.TotalAmount),
                    TotalTransactions = g.Count(),
                    TotalUnitsSold = g.SelectMany(so => so.Items).Sum(item => item.Quantity)
                })
                .ToListAsync();

            var comparisonList = branches
                .Where(b => dto.BranchIds == null || !dto.BranchIds.Any() || dto.BranchIds.Contains(b.BranchId))
                .Select(b =>
                {
                    var stats = branchData.FirstOrDefault(d => d.BranchId == b.BranchId);
                    return new BranchComparisonItemDTO
                    {
                        BranchId = b.BranchId,
                        BranchName = b.BranchLocation,
                        TotalRevenue = stats?.TotalRevenue ?? 0m,
                        TotalTransactions = stats?.TotalTransactions ?? 0,
                        TotalUnitsSold = stats?.TotalUnitsSold ?? 0
                    };
                }).ToList();

            return ServiceResult.Ok(new BranchComparisonDTO
            {
                FromDate = dto.FromDate ?? DateTime.MinValue,
                ToDate = dto.ToDate ?? DateTime.MaxValue,
                BranchMetrics = comparisonList
            });
        }

        public async Task<ServiceResult> GetSalesReportAsync(BranchTransactionQuery dto, ClaimsGetter claims)
        {
            var salesQuery = dbContext.SalesOrderDetails
                .Include(item => item.Sales)
                .Include(item => item.Products)
                .AsQueryable();

            if (claims.Role.ToUpper() != "OWNER")
            {
                salesQuery = salesQuery.Where(item => item.Sales.BranchId == Convert.ToInt32(claims.BranchId));
            }
            else if (dto.BranchIds != null && dto.BranchIds.Any())
            {
                salesQuery = salesQuery.Where(item => dto.BranchIds.Contains(item.Sales.BranchId));
            }

            if (dto.FromDate.HasValue)
            {
                var fromDate = FilipinoTime.StartOfDayUtc(dto.FromDate.Value);

                salesQuery = salesQuery.Where(item => item.Sales.SalesTimestamp >= fromDate);
            }
            if (dto.ToDate.HasValue)
            {
                var toDate = FilipinoTime.EndOfDayUtc(dto.ToDate.Value);

                salesQuery = salesQuery.Where(item => item.Sales.SalesTimestamp <= toDate);
            }

            var productStats = await salesQuery
                .Where(item => item.Products != null)
                .GroupBy(item => new { item.ProductId, item.Products.ProductName })
                .Select(g => new ProductPerformanceDTO
                {
                    ProductId = g.Key.ProductId,
                    ProductName = g.Key.ProductName ?? "Unknown",
                    TotalUnitsSold = g.Sum(item => item.Quantity),
                    TotalRevenue = g.Sum(item => item.Quantity * item.UnitPrice)
                })
                .ToListAsync();

            var report = new SalesReportDTO
            {
                FromDate = dto.FromDate ?? DateTime.MinValue,
                ToDate = dto.ToDate ?? DateTime.MaxValue,
                TotalRevenue = productStats.Sum(x => x.TotalRevenue),
                Top10ByUnits = productStats.OrderByDescending(x => x.TotalUnitsSold).Take(10).ToList(),
                Bottom10ByUnits = productStats.OrderBy(x => x.TotalUnitsSold).Take(10).ToList(),
                Top10ByRevenue = productStats.OrderByDescending(x => x.TotalRevenue).Take(10).ToList(),
                Bottom10ByRevenue = productStats.OrderBy(x => x.TotalRevenue).Take(10).ToList()
            };

            return ServiceResult.Ok(report);
        }
    }
}
