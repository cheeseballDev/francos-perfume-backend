
using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.InventoryDTOs;
using Microsoft.AspNetCore.Mvc;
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
                .Where(i => i.Products.ProductStatus == null || i.Products.ProductStatus.ToLower() != "archived")
                .AsQueryable();

            if (claims.Role.ToUpper() != "OWNER")
            {
                var branchId = int.Parse(claims.BranchId);
                query = query.Where(i => i.BranchId == branchId);
            }

            var lowStockQuery = query
               .Select(i => new
               {
                   i.ProductId,
                   i.Products!.ProductDisplayId,
                   i.Products.ProductName,
                   i.Products.ProductType,
                   i.Products.ProductGender,
                   i.Products.ProductImageUrl,
                   i.Products.ProductPrice,
                   i.BranchId,
                   BranchDisplayId = i.Branch != null ? i.Branch.BranchDisplayId : null,
                   BranchName = i.Branch != null ? i.Branch.BranchLocation : null,
                   Quantity = dbContext.InventoryBatchItems
                       .Where(b => b.ProductId == i.ProductId && b.InventoryBatch.BranchId == i.BranchId)
                       .Sum(b => (int?)b.Quantity) ?? 0
               })
               .Where(x => x.Quantity <= 20);

            var lowStockProductCount = await lowStockQuery.CountAsync();

            var lowStockProductsList = (await lowStockQuery
                    .OrderBy(x => x.Quantity)
                    .ThenBy(x => x.ProductName)
                    .Take(20)
                    .ToListAsync())
                .Select(x => new DisplayInventoryDTO
                {
                    ProductId = x.ProductId,
                    ProductDisplayId = x.ProductDisplayId,
                    ProductName = x.ProductName,
                    ProductType = x.ProductType,
                    ProductGender = x.ProductGender,
                    ProductImageUrl = x.ProductImageUrl,
                    ProductPrice = x.ProductPrice,
                    BranchId = x.BranchId,
                    BranchDisplayId = x.BranchDisplayId,
                    BranchName = x.BranchName,
                    ProductQuantity = x.Quantity,
                    StockWarning = x.Quantity == 0 ? "Out of stock" : "Low stock"
                })
                .ToList();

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

            var upcomingDeliveriesCount = await query.CountAsync();
            var upcomingDeliveriesList = await query
                .OrderByDescending(d => d.CreatedAt)
                .Take(5)
                .Select(d => new
                {
                    d.DeliveryId,
                    d.DeliveryDisplayId,
                    d.DeliveryStatus,
                    d.CreatedAt,
                    FromBranch = d.FromBranch ?? dbContext.Branches.Where(b => b.BranchId == d.FromBranchId).Select(b => b.BranchLocation).FirstOrDefault(),
                    ToBranch = d.ToBranch ?? dbContext.Branches.Where(b => b.BranchId == d.ToBranchId).Select(b => b.BranchLocation).FirstOrDefault()
                })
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

        public async Task<ServiceResult> GetTotalRevenueKPI(ClaimsGetter claims, [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate)
        {
            var userRole = claims.Role.ToUpper();
            var userBranchId = int.Parse(claims.BranchId);

            var query = dbContext.SalesOrders.AsQueryable();

            if (userRole != "OWNER")
            {
                query = query.Where(s => s.BranchId == userBranchId);
            }
            else
            {
                query = query.Where(s => dbContext.Branches.Any(b => b.BranchId == s.BranchId));
            }

            var effectiveFromDate = fromDate ?? new DateTime(DateTime.UtcNow.Year, 1, 1);
            var effectiveToDate = toDate ?? DateTime.UtcNow;

            query = query.Where(s => s.SalesTimestamp >= FilipinoTime.StartOfDayUtc(effectiveFromDate) && s.SalesTimestamp <= FilipinoTime.EndOfDayUtc(effectiveToDate));

            var totalRevenue = await query.SumAsync(s => (decimal?)s.TotalAmount) ?? 0;

            return ServiceResult.Ok(new
            {
                totalRevenue
            });
        }

        public async Task<ServiceResult> GetRecentTransactionsKPI(ClaimsGetter claims, [FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate)
        {
            var userRole = claims.Role.ToUpper();
            var userBranchId = int.Parse(claims.BranchId);

            var branchQuery = dbContext.SalesOrders.AsQueryable();

            if (userRole != "OWNER")
            {
                branchQuery = branchQuery.Where(s => s.BranchId == userBranchId);
            }

            var countQuery = branchQuery;

            if (fromDate.HasValue)
            {
                var from = FilipinoTime.StartOfDayUtc(fromDate.Value);
                countQuery = countQuery.Where(s => s.SalesTimestamp >= from);
            }

            if (toDate.HasValue)
            {
                var to = FilipinoTime.EndOfDayUtc(toDate.Value);
                countQuery = countQuery.Where(s => s.SalesTimestamp <= to);
            }

            var totalTransactionsCount = await countQuery.CountAsync();

            var listQuery = branchQuery;

            if (userRole == "STAFF")
            {
                var todayStart = FilipinoTime.StartOfDayUtc(FilipinoTime.NowPh);
                var todayEnd = FilipinoTime.EndOfDayUtc(FilipinoTime.NowPh);
                listQuery = listQuery.Where(s => s.SalesTimestamp >= todayStart && s.SalesTimestamp <= todayEnd);
            }

            var recentTransactionsList = await listQuery
                .OrderByDescending(s => s.SalesOrderId)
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

