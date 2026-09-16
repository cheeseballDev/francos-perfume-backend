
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

            var upcomingDeliveries = await query.CountAsync();

            return ServiceResult.Ok(new
            {
                upcomingDeliveries
            });
        }
    }
}

