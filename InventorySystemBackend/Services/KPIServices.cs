
using InventorySystemBackend.Data;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services
{
    public class KPIServices
    {
        private readonly DatabaseContext dbContext;

        public KPIServices(DatabaseContext dbContext)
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

            var lowStockProductsList = await query
                .Where(i =>
                    (dbContext.InventoryBatchItems
                        .Where(b =>
                            b.ProductId == i.ProductId &&
                            b.InventoryBatch.BranchId == i.BranchId)
                        .Sum(b => (int?)b.Quantity) ?? 0) < 4
                )
                .ToListAsync();

            var lowStockProductCount = lowStockProductsList.Count;

            return ServiceResult.Ok(new
            {
                lowStockProductsList,
                lowStockProductCount
            });
        }

        public async Task<ServiceResult> GetRequestsInUserStageKPI(ClaimsGetter claims)
        {
            var userId = int.Parse(claims.EmployeeId);
            var userRole = claims.Role.ToUpper();
            var userBranchId = int.Parse(claims.BranchId);

            var requestsInStage = await dbContext.Requests
                .Where(r => r.RequestStatus != "COMPLETED" &&
                           r.RequestStatus != "REJECTED" &&
                           r.RequestStatus != "CANCELLED")
                .Where(r => r.RequestApprovals
                    .Any(a => a.Status == "PENDING" &&
                             (
                                 (a.Stage == "OWNER" && userRole == "OWNER") ||
                                 (a.Stage == "SOURCE BRANCH MANAGER" &&
                                  userRole == "MANAGER" &&
                                  userBranchId == r.FromBranchId) ||
                                 (a.Stage == "DESTINATION BRANCH MANAGER" &&
                                  userRole == "MANAGER" &&
                                  userBranchId == r.ToBranchId)
                             ))
                )
                .CountAsync();

            return ServiceResult.Ok(new
            {
                requestsInStage
            });
        }

        public async Task<ServiceResult> GetUpcomingDeliveriesKPI(ClaimsGetter claims)
        {
            var userId = int.Parse(claims.EmployeeId);
            var userRole = claims.Role.ToUpper();
            var userBranchId = int.Parse(claims.BranchId);

            var query = dbContext.Deliveries
                .Where(d => d.DeliveryStatus == "PENDING DISPATCH" || d.DeliveryStatus == "IN TRANSIT");

            if (userRole.ToUpper() != "OWNER")
            {
                query = query.Where(d => d.FromBranchId == userBranchId || d.ToBranchId == userBranchId);
            }

            var upcomingDeliveriesCount = await query.ToListAsync();
            var upcomingDeliveriesList = await query
               .OrderByDescending(d => d.CreatedAt)
               .Take(5)
               .ToListAsync();

            return ServiceResult.Ok(new
            {
                upcomingDeliveriesList,
                upcomingDeliveriesCount
            });
        }

        public async Task<ServiceResult> GetPendingApprovalsKPI(ClaimsGetter claims)
        {
            var userId = int.Parse(claims.EmployeeId);
            var userRole = claims.Role.ToUpper();
            var userBranchId = int.Parse(claims.BranchId);

            var pendingApprovalsList = await dbContext.RequestApprovals
                .Where(a => a.Status == "PENDING" && ((a.Stage == "OWNER" && userRole == "OWNER") ||
                    (a.Stage == "SOURCE BRANCH MANAGER" && userRole == "MANAGER" && userBranchId == a.Request.FromBranchId) ||
                    (a.Stage == "DESTINATION BRANCH MANAGER" && userRole == "MANAGER" && userBranchId == a.Request.ToBranchId)))
                    .ToListAsync();

            var pendingApprovalsCount = pendingApprovalsList.Count;

            return ServiceResult.Ok(new
            {
                pendingApprovalsList,
                pendingApprovalsCount
            });
        }

        public async Task<ServiceResult> GetTotalRevenueKPI(ClaimsGetter claims)
        {
            var userRole = claims.Role.ToUpper();
            var userBranchId = int.Parse(claims.BranchId);

            var query = dbContext.SalesOrders.AsQueryable();

            if (userRole != "OWNER")
            {
                query = query.Where(s => s.BranchId == userBranchId);
            }

            var totalRevenue = await query.SumAsync(s => (decimal?)s.TotalAmount) ?? 0;

            return ServiceResult.Ok(new
            {
                totalRevenue
            });
        }

        public async Task<ServiceResult> GetRecentTransactionsKPI(ClaimsGetter claims)
        {
            var userRole = claims.Role.ToUpper();
            var userBranchId = int.Parse(claims.BranchId);

            var query = dbContext.SalesOrders.AsQueryable();

            if (userRole != "OWNER")
            {
                query = query.Where(s => s.BranchId == userBranchId);
            }

            var totalTransactionsCount = await query.CountAsync();

            var recentTransactionsList = await query
                .OrderByDescending(s => s.SalesTimestamp)
                .Take(5)
                .Select(s => new
                {
                    s.SalesOrderId,
                    s.SalesTimestamp,
                    s.TotalAmount,
                    s.BranchId
                })
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                recentTransactionsList,
                totalTransactionsCount
            });
        }

        public async Task<ServiceResult> GetInventoryStockCountKPI(ClaimsGetter claims)
        {
            var userRole = claims.Role.ToUpper();
            var userBranchId = int.Parse(claims.BranchId);

            var query = dbContext.InventoryBatchItems
                .Where(b => dbContext.Products.Any(p => p.ProductId == b.ProductId && (p.ProductStatus == null || p.ProductStatus.ToUpper() != "ARCHIVED")));

            if (userRole != "OWNER")
            {
                query = query.Where(b => b.InventoryBatch.BranchId == userBranchId);
            }

            var inventoryCount = await query.SumAsync(b => (int?)b.Quantity) ?? 0;

            return ServiceResult.Ok(new
            {
                inventoryCount
            });
        }
    }
}

