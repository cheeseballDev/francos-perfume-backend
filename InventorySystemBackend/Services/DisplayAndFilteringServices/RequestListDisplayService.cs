using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.DeliveryDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.DTOs.RequestDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace InventorySystemBackend.Services.DisplayAndFilteringServices
{
    public class RequestListDisplayService
    {
        private readonly DatabaseContext dbContext;

        public RequestListDisplayService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> DisplayRequests(RequestFilterDTO filter, ClaimsGetter claims, CancellationToken cancellationToken = default)
        {
            var branchIdInt = 0;
            int.TryParse(claims.BranchId, out branchIdInt);
            var query = dbContext.Requests
                .Include(r => r.FromBranch)
                .Include(r => r.ToBranch)
                .Include(r => r.Employee)
                .Include(r => r.RequestItems)
                .Include(r => r.RequestApprovals)
                .AsQueryable();

            if (claims.Role != "OWNER")
            {
                query = query.Where(r =>
                    r.FromBranchId == Convert.ToInt32(claims.BranchId) ||
                    r.ToBranchId == Convert.ToInt32(claims.BranchId));
            }

            var pendingRequestsCount = await query.CountAsync(r => r.RequestStatus == "PENDING", cancellationToken);
            var pendingInboundRequestsCount = await query.CountAsync(r => r.RequestStatus == "PENDING" && r.ToBranchId == branchIdInt, cancellationToken);
            var pendingOutboundRequestsCount = await query.CountAsync(r => r.RequestStatus == "PENDING" && r.FromBranchId == branchIdInt, cancellationToken);
            var pendingDispatchRequestsCount = await query.CountAsync(r => r.RequestStatus == "PENDING DISPATCH", cancellationToken);
            var pendingInboundDispatchRequestsCount = await query.CountAsync(r => r.RequestStatus == "PENDING DISPATCH" && r.ToBranchId == branchIdInt, cancellationToken);
            var pendingOutboundDispatchRequestsCount = await query.CountAsync(r => r.RequestStatus == "PENDING DISPATCH" && r.FromBranchId == branchIdInt, cancellationToken);
            var completedRequestCount = await query.CountAsync(r => r.RequestStatus == "COMPLETED", cancellationToken);

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                query = query.Where(r =>
                    EF.Functions.ILike(r.RequestDisplayId, $"%{filter.Search}%") ||
                    //EF.Functions.ILike(r.RequestStatus, $"%{filter.Search}%") ||
                    EF.Functions.ILike(r.RequestMessage, $"%{filter.Search}%") ||
                    r.RequestItems.Any(ri => EF.Functions.ILike(ri.Product.ProductName, $"%{filter.Search}%")));
            }

            if (filter.FromDate.HasValue)
            {
                var fromDate = FilipinoTime.StartOfDayUtc(filter.FromDate.Value);

                query = query.Where(i => i.RequestDateSubmitted >= fromDate);
            }

            if (filter.ToDate.HasValue)
            {
                var toDate = FilipinoTime.EndOfDayUtc(filter.ToDate.Value);

                query = query.Where(i => i.RequestDateSubmitted <= toDate);
            }

            if (filter.RequestStatus?.Any() == true)
            {
                if (filter.RequestStatus?.Any() == true)
                {
                    var statuses = filter.RequestStatus
                        .Where(s => !string.IsNullOrWhiteSpace(s))
                        .Select(s => s.Trim().ToUpper())
                        .ToList();
                    query = query.Where(r => statuses.Contains(r.RequestStatus));
                }

                if (!string.IsNullOrWhiteSpace(filter.Direction))
                {
                    if (filter.Direction == "INBOUND")
                        query = query.Where(r => r.ToBranchId == branchIdInt);
                    else if (filter.Direction == "OUTBOUND")
                        query = query.Where(r => r.FromBranchId == branchIdInt);
                }

                if (!string.IsNullOrWhiteSpace(filter.FromBranches))
                {
                    var from = filter.FromBranches.Trim();
                    query = query.Where(r => r.FromBranch != null && r.FromBranch.BranchLocation == from);
                }

                if (!string.IsNullOrWhiteSpace(filter.ToBranches))
                {
                    var to = filter.ToBranches.Trim();
                    query = query.Where(r => r.ToBranch != null && r.ToBranch.BranchLocation == to);
                }

                if (filter.RequestStages?.Any() == true)
                {
                    var stages = filter.RequestStages
                        .Where(s => !string.IsNullOrWhiteSpace(s))
                        .Select(s => s.Trim().ToUpper())
                        .ToList();

                    query = query.Where(r => stages.Contains(
                        r.RequestApprovals
                            .Where(a => a.Status == "PENDING")
                            .OrderBy(a => a.ApprovalOrder)
                            .Select(a => a.Stage)
                            .FirstOrDefault()));
                }
            }

            if (!string.IsNullOrWhiteSpace(filter.Direction))
            {
                if (filter.Direction == "INBOUND")
                {
                    query = query.Where(r => r.ToBranchId == Convert.ToInt32(claims.BranchId));
                }
                else if (filter.Direction == "OUTBOUND")
                {
                    query = query.Where(r => r.FromBranchId == Convert.ToInt32(claims.BranchId));
                }
            }

            if(!string.IsNullOrWhiteSpace(filter.FromBranches))
            {
                query = query.Where(r => r.FromBranchName == filter.FromBranches);
            }

            if(!string.IsNullOrWhiteSpace(filter.ToBranches))
            {
                query = query.Where(r => r.ToBranchName == filter.ToBranches);
            }

            if (filter.Status?.Any() == true)
            {
                query = query.Where(r => filter.Status.Contains(r.RequestStatus));
            }

            if (filter.RequestStages?.Any() == true)
            {
                query = query.Where(r => r.RequestApprovals.Any(a => filter.RequestStages.Contains(a.Stage)));
            }

            var totalRequests = await query.CountAsync();

            var totalRequestPages = (int)Math.Ceiling(
                totalRequests / (double)filter.PageSize);

            var data = await query
                .OrderByDescending(r => r.RequestDateSubmitted)
                .Skip((filter.PageCount - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(r => new DisplayRequestDTO
                {
                    RequestId = r.RequestId,
                    RequestDisplayId = r.RequestDisplayId,
                    
                    DeliveryDisplayId = dbContext.Deliveries
                        .Where(d => d.RequestId == r.RequestId)
                        .Select(d => d.DeliveryDisplayId)
                        .FirstOrDefault() ?? "N/A",
                    FromBranchId = r.FromBranchId,
                    ToBranchId = r.ToBranchId,
                    RequestedFrom = r.FromBranch != null ? (r.FromBranch.BranchLocation ?? "Unknown") : "Unknown",
                    DeliveredTo = r.ToBranch != null ? (r.ToBranch.BranchLocation ?? "Unknown") : "Unknown",
                    EmployeeDisplayId = r.Employee != null ? (r.Employee.EmployeeDisplayId ?? "Unknown") : "Unknown",
                    RequestorEmployeeId = r.RequestorEmployeeId,
                    EmployeeName = r.Employee != null ? (r.Employee.FirstName + " " + r.Employee.LastName ?? "Unknown") : "Unknown",
                    RequestStatus = r.RequestStatus ?? string.Empty,
                    RequestStage = (r.RequestApprovals != null && r.RequestApprovals.Any(a => a.Status == "PENDING"))
                        ? r.RequestApprovals
                            .Where(a => a.Status == "PENDING")
                            .OrderBy(a => a.ApprovalOrder)
                            .Select(a => a.Stage)
                            .FirstOrDefault() ?? string.Empty
                        : "APPROVED",
                    RequestDirection = (r.FromBranchId == Convert.ToInt32(claims.BranchId)) ? "OUTBOUND" : "INBOUND",
                    RequestMessage = r.RequestMessage,
                    RequestComment = r.RequestComment,
                    RequestDateSubmitted = r.RequestDateSubmitted,
                    ItemCount = r.RequestItems != null ? r.RequestItems.Count : 0
                })
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                pendingRequestsCount,
                pendingInboundRequestsCount,
                pendingOutboundRequestsCount,
                pendingDispatchRequestsCount,
                pendingInboundDispatchRequestsCount,
                pendingOutboundDispatchRequestsCount,
                completedRequestCount,
                totalRequests,
                totalRequestPages,
                filter.PageCount,
                filter.PageSize,
                data
            });
        }

        public async Task<ServiceResult> RequestDetails(int id, ClaimsGetter claims)
        {
            try
            {
                var request = await dbContext.Requests
                    .Include(r => r.FromBranch)
                    .Include(r => r.ToBranch)
                    .Include(r => r.Employee)
                    .Include(r => r.RequestItems)
                        .ThenInclude(ri => ri.Product)
                    .Include(r => r.RequestApprovals)
                        .ThenInclude(a => a.ApproverIdForeign)
                    .FirstOrDefaultAsync(r => r.RequestId == id);

                if (request == null)
                    return ServiceResult.Fail("Request not found");

                var itemsList = request.RequestItems?
                    .Select(i => new DisplayRequestItemDetailsDTO
                    {
                        RequestItemId = i.RequestItemId,
                        ProductId = i.ProductId,
                        ProductDisplayId = i.Product != null ? i.Product.ProductDisplayId : "Unknown",
                        ProductName = i.Product != null ? i.Product.ProductName : "Unknown",
                        RequestedQty = i.RequestedQty,
                        ReceivedQty = i.ReceivedQty,
                        ItemStatus = i.ItemStatus,
                        Remarks = i.Remarks
                    })
                    .ToList() ?? new List<DisplayRequestItemDetailsDTO>();

                var approvalsList = request.RequestApprovals?
                    .Where(a => a.Status != "BYPASSED")
                    .OrderBy(a => a.ApprovalOrder)
                    .Select(a => new DisplayRequestApprovalDetailsDTO
                    {
                        Stage = a.Stage,
                        Status = a.Status,
                        Remarks = a.Remarks,
                        ApprovedAt = a.ApprovedAt,
                        ApproverId = a.ApproverIdForeign?.EmployeeDisplayId,
                        ApproverName = a.ApproverIdForeign != null ? (a.ApproverIdForeign.FirstName + " " + a.ApproverIdForeign.LastName ?? "Unknown") : "Unknown",
                        RequesterEmployeeId = (
                            from r in dbContext.RequestApprovals
                            join e in dbContext.EmployeeProfiles
                                on r.RequesterEmployeeId equals e.EmployeeId
                            select e.EmployeeDisplayId
                        ).FirstOrDefault(),
                        RequesterEmployeeRole = (
                            from r in dbContext.RequestApprovals
                            join e in dbContext.EmployeeAuths
                                on r.RequesterEmployeeId equals e.EmployeeId
                            select e.EmployeeRole
                        ).FirstOrDefault(),
                        FromBranchName = (
                            from r in dbContext.RequestApprovals
                            join b in dbContext.Branches
                                on r.FromBranchId equals b.BranchId
                            select b.BranchLocation
                        ).FirstOrDefault(),
                        ToBranchName = (
                            from r in dbContext.RequestApprovals
                            join b in dbContext.Branches
                                on r.ToBranchId equals b.BranchId
                            select b.BranchLocation
                        ).FirstOrDefault()
                    })
                    .ToList() ?? new List<DisplayRequestApprovalDetailsDTO>();

                var result = new DisplayRequestDetailsDTO
                {
                    RequestId = request.RequestId,
                    RequestDisplayId = request.RequestDisplayId,
                    DeliveryDisplayId = dbContext.Deliveries
                        .Where(d => d.RequestId == request.RequestId)
                        .Select(d => d.DeliveryDisplayId)
                        .FirstOrDefault() ?? "N/A",
                    FromBranchId = request.FromBranchId,
                    ToBranchId = request.ToBranchId,
                    RequestedFrom = request.FromBranch?.BranchLocation ?? "Unknown",
                    DeliveredTo = request.ToBranch?.BranchLocation ?? "Unknown",
                    RequestorEmployeeId = request.RequestorEmployeeId,
                    EmployeeDisplayId = request.Employee?.EmployeeDisplayId ?? "Unknown",
                    EmployeeName = request.Employee != null ? (request.Employee.FirstName + " " + request.Employee.LastName ?? "Unknown") : "Unknown",
                    RequestStatus = request.RequestStatus ?? string.Empty,
                    RequestDirection = request.FromBranchId == Convert.ToInt32(claims.BranchId) ? "OUTBOUND" : "INBOUND",
                    RequestMessage = request.RequestMessage ?? string.Empty,
                    RequestComment = request.RequestComment ?? string.Empty,
                    RequestDateSubmitted = request.RequestDateSubmitted,

                    Items = itemsList,
                    Approvals = approvalsList
                };

                return ServiceResult.Ok(result);
            }
            catch (Exception ex)
            {
                return ServiceResult.Fail($"Error loading request details: {ex.Message}");
            }
        }

        public async Task<ServiceResult> RequestFilters(ClaimsGetter claims, int? selectedBranchId = null)
        {
            var requestStatus = await dbContext.Requests
                .AsNoTracking()
                .Where(r => r.RequestStatus != null)
                .Select(r => r.RequestStatus)
                .Distinct()
                .ToListAsync(); 

            var branches = await dbContext.Branches
                .AsNoTracking()
                .Select(b => new
                {
                    b.BranchId,
                    b.BranchLocation
                })
                .ToListAsync();

            var fromBranches = await dbContext.Requests
                .AsNoTracking()
                .Where(d => d.FromBranchName != null)
                .Select(d => d.FromBranchName)
                .Distinct()
                .ToListAsync();

            var toBranches = await dbContext.Requests
                .AsNoTracking()
                .Where(d => d.ToBranchName != null)
                .Select(d => d.ToBranchName)
                .Distinct()
                .ToListAsync();

            var branchId = Convert.ToInt32(claims.BranchId);

            var requestStages = await dbContext.RequestApprovals
                .AsNoTracking()
                .Where(a => a.FromBranchId == branchId || a.ToBranchId == branchId)
                .Select(a => a.Stage)
                .Distinct()
                .ToListAsync();

            var direction = await dbContext.Requests
                .AsNoTracking()
                .Where(r => r.FromBranchId == branchId || r.ToBranchId == branchId)
                .Select(r => r.FromBranchId == branchId ? "OUTBOUND" : "INBOUND")
                .Distinct()
                .ToListAsync();

            List<RequestProductFilterDTO> products;

            var targetInventoryBranchId = selectedBranchId ?? branchId;
            var targetBranchLocation = branches
                .Where(b => b.BranchId == targetInventoryBranchId)
                .Select(b => b.BranchLocation)
                .FirstOrDefault();

            bool isWarehouse = string.Equals(targetBranchLocation, "WAREHOUSE", StringComparison.OrdinalIgnoreCase);

            if (string.Equals(claims.Role, "OWNER", StringComparison.OrdinalIgnoreCase) && selectedBranchId == null || isWarehouse)
            {
                products = await dbContext.Products
                    .AsNoTracking()
                    .Where(p => p.ProductStatus != "ARCHIVED")
                    .Select(p => new RequestProductFilterDTO
                    {
                        ProductId = p.ProductId,
                        ProductName = p.ProductName,
                        ProductQty = 0
                    })
            .ToListAsync();
            }
            else
            {
                products = await dbContext.Inventories
                    .AsNoTracking()
                    .Where(i => i.BranchId == targetInventoryBranchId && i.Products.ProductStatus != "ARCHIVED")
                    .GroupJoin(
                        dbContext.InventoryBatchItems,
                        i => new { i.Products.ProductId, i.BranchId },
                        ibi => new { ibi.ProductId, BranchId = ibi.InventoryBatch.BranchId },
                        (i, batchItems) => new RequestProductFilterDTO
                        {
                            ProductId = i.Products.ProductId,
                            ProductName = i.Products.ProductName,
                            ProductQty = batchItems.Sum(x => x.Quantity)
                        }
                    )
                    .ToListAsync();
            }

            return ServiceResult.Ok(new
            {
                requestStatus,
                fromBranches,
                toBranches,
                branches,
                direction,
                requestStages,
                products
            });
        }

        public async Task<ServiceResult> RequestSummary(int id)
        {
            var request = await dbContext.Requests
                .FirstOrDefaultAsync(r => r.RequestId == id);

            if (request == null)
            {
                return ServiceResult.Fail("Request not found.");
            }

            var products = await dbContext.RequestItems
                .Where(p => p.RequestId == id)
                .ToListAsync();

            var result = new RequestSummaryDTO
            {
                RequestId = id,
                ProductCount = products.Count,
                TotalUnits = products.Sum(p => p.RequestedQty)
            };

            return ServiceResult.Ok(result);
        }

    }
}