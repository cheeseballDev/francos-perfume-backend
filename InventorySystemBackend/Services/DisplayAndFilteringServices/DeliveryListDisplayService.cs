using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.DeliveryDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;
namespace InventorySystemBackend.Services.DisplayAndFilteringServices
{
    public class DeliveryListDisplayService
    {
        private readonly DatabaseContext dbContext;
        public DeliveryListDisplayService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> DisplayDeliveries(DeliveryFilterDTO filter, ClaimsGetter claims, CancellationToken cancellationToken = default)
        {
            var branchIdInt = 0;
            int.TryParse(claims.BranchId, out branchIdInt);
            var query = dbContext.Deliveries.AsQueryable();

            if (claims.Role.ToUpper() != "OWNER")
            {
                query = query.Where(d =>
                    d.FromBranchId == Convert.ToInt32(claims.BranchId) ||
                    d.ToBranchId == Convert.ToInt32(claims.BranchId));
            }

            var pendingDispatchCount = await query.CountAsync(d => d.DeliveryStatus == "PENDING DISPATCH", cancellationToken);
            var pendingDispatchInboundCount = await query.CountAsync(d => d.DeliveryStatus == "PENDING DISPATCH" && d.ToBranchId == branchIdInt, cancellationToken);
            var pendingDispatchOutboundCount = await query.CountAsync(d => d.DeliveryStatus == "PENDING DISPATCH" && d.FromBranchId == branchIdInt, cancellationToken);
            var outboundDeliveriesCount = await query.CountAsync(d => d.FromBranchId == branchIdInt, cancellationToken);
            var incompleteOutboundDeliveriesCount = await query.CountAsync(d => d.FromBranchId == branchIdInt && d.DeliveryStatus != "COMPLETED" && d.DeliveryStatus != "CANCELLED", cancellationToken);
            var inboundDeliveriesCount = await query.CountAsync(d => d.ToBranchId == branchIdInt, cancellationToken);
            var incompleteInboundDeliveriesCount = await query.CountAsync(d => d.ToBranchId == branchIdInt && d.DeliveryStatus != "COMPLETED", cancellationToken);
            var completedDeliveriesCount = await query.CountAsync(d => d.DeliveryStatus == "COMPLETED", cancellationToken); 
            var completedInboundDeliveriesCount = await query.CountAsync(d => d.ToBranchId == branchIdInt && d.DeliveryStatus == "COMPLETED", cancellationToken);
            var completedOutboundDeliveriesCount = await query.CountAsync(d => d.FromBranchId == branchIdInt && d.DeliveryStatus == "COMPLETED", cancellationToken);

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                query = query.Where(d =>
                    (d.DeliveryDisplayId != null && EF.Functions.ILike(d.DeliveryDisplayId, $"%{filter.Search}%")) ||
                    (d.DeliveryItems != null && d.DeliveryItems.Any(i => EF.Functions.Like(i.Product.ProductName, $"%{filter.Search}%"))) ||
                    (d.DeliveryStatus != null && EF.Functions.ILike(d.DeliveryStatus, $"%{filter.Search}%")));
            }

            if (filter.FromDate.HasValue)
            {
                var fromDate = FilipinoTime.StartOfDayUtc(filter.FromDate.Value);

                query = query.Where(i => i.CreatedAt >= fromDate);
            }

            if (filter.ToDate.HasValue)
            {
                var toDate = FilipinoTime.EndOfDayUtc(filter.ToDate.Value);

                query = query.Where(i => i.CreatedAt <= toDate);
            }

            if (!string.IsNullOrWhiteSpace(filter.FromBranch))
            {
                query = query.Where(d => d.FromBranch == filter.FromBranch);
            }

            if (!string.IsNullOrWhiteSpace(filter.ToBranch))
            {
                query = query.Where(d => d.ToBranch == filter.ToBranch);
            }

            if (filter.Status?.Any() == true)
            {
                query = query.Where(d => filter.Status.Contains(d.DeliveryStatus));
            }

            if (!string.IsNullOrWhiteSpace(filter.Direction))
            {
                if (filter.Direction == "INBOUND")
                {
                    query = query.Where(d => d.ToBranchId == Convert.ToInt32(claims.BranchId));
                }
                else if (filter.Direction == "OUTBOUND")
                {
                    query = query.Where(d => d.FromBranchId == Convert.ToInt32(claims.BranchId));
                }
            }

            var totalDeliveries = await query.CountAsync();

            var totalDeliveryPages = (int)Math.Ceiling(
                totalDeliveries / (double)filter.PageSize);

            int.TryParse(claims.BranchId, out branchIdInt);

            var data = await query
                .OrderByDescending(d => d.CreatedAt)
                .Skip((filter.PageCount - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(d => new DisplayDeliveryDTO
                {
                    DeliveryId = d.DeliveryId,
                    DeliveryDisplayId = d.DeliveryDisplayId ?? string.Empty,
                    RequestDisplayId = d.Request.RequestDisplayId ?? string.Empty,
                    Direction = d.FromBranchId == branchIdInt ? "OUTBOUND" : "INBOUND",
                    DeliveryStatus = d.DeliveryStatus ?? string.Empty,
                    FromBranchName = d.FromBranch ?? "Unknown",
                    ToBranchName = d.ToBranch ?? "Unknown",
                    CreatedAt = d.CreatedAt,
                    ItemCount = d.DeliveryItems != null ? d.DeliveryItems.Count : 0,
                    TotalUnits = d.DeliveryItems != null ? d.DeliveryItems.Sum(i => i.Quantity) : 0,
                    Items = d.DeliveryItems != null
                    ? d.DeliveryItems
                        .Select(i => new DeliveryItemDTO
                        {
                            DeliveryItemId = i.DeliveryitemId,
                            ProductId = i.ProductId,
                            ProductDisplayId = i.Product != null ? i.Product.ProductDisplayId ?? string.Empty : string.Empty,
                            ProductName = i.Product != null ? i.Product.ProductName : "Unknown",
                            Quantity = i.Quantity,
                            Status = i.Status ?? string.Empty
                        })
                        .ToList()
                    : new List<DeliveryItemDTO>()
                })
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                pendingDispatchCount,
                pendingDispatchInboundCount,
                pendingDispatchOutboundCount,
                outboundDeliveriesCount,
                incompleteOutboundDeliveriesCount,
                inboundDeliveriesCount,
                incompleteInboundDeliveriesCount,
                completedDeliveriesCount,
                completedInboundDeliveriesCount,
                completedOutboundDeliveriesCount,
                totalDeliveries,
                totalDeliveryPages,
                filter.PageCount,
                filter.PageSize,
                data
            });
        }

        public async Task<ServiceResult> DisplayDeliveryDetails(int deliveryId, ClaimsGetter claims)
        {
            var delivery = await dbContext.Deliveries
                .Include(d => d.Request)
                    .ThenInclude(r => r.RequestItems)
                .Include(d => d.DeliveryItems)
                    .ThenInclude(i => i.Product)
                .FirstOrDefaultAsync(d => d.DeliveryId == deliveryId);

            if (delivery == null)
                return ServiceResult.Fail("Delivery not found");

            var createdBy = await dbContext.EmployeeProfiles
                .Where(e => e.EmployeeId == delivery.Request.RequestorEmployeeId)
                .Select(e => e.FirstName + " " + e.LastName)
                .FirstOrDefaultAsync();

            var result = new DisplayDeliveryDetailsDTO
            {
                DeliveryId = delivery.DeliveryId,
                Comment = delivery.Comment,
                RequestRemarks = delivery.Request.RequestItems.FirstOrDefault()?.Remarks,
                RequestMessage = delivery.RequestMessage,
                DeliveryDisplayId = delivery.DeliveryDisplayId,
                DeliveryStatus = delivery.DeliveryStatus,
                Direction = delivery.FromBranchId == Convert.ToInt32(claims.BranchId) ? "OUTBOUND" : "INBOUND",
                FromBranchName = delivery.FromBranch,
                ToBranchName = delivery.ToBranch,
                CreatedAt = delivery.CreatedAt,
                CreatedBy = createdBy,
                Items = delivery.DeliveryItems != null
                    ? delivery.DeliveryItems
                        .Select(i => new DeliveryItemDTO
                        {
                            DeliveryItemId = i.DeliveryitemId,
                            ProductId = i.ProductId,
                            ProductDisplayId = i.Product != null ? i.Product.ProductDisplayId ?? string.Empty : string.Empty,
                            ProductName = i.Product != null ? i.Product.ProductName : "Unknown",
                            Quantity = i.Quantity,
                            Status = i.Status,
                            RequestItemId = delivery.Request?.RequestItems != null ? delivery.Request.RequestItems
                                    .Where(ri => ri.ProductId == i.ProductId)
                                    .Select(ri => ri.RequestItemId)
                                    .FirstOrDefault() : 0,
                            ReceivedQty = delivery.Request?.RequestItems != null ? delivery.Request.RequestItems
                                    .Where(ri => ri.ProductId == i.ProductId)
                                    .Select(ri => ri.ReceivedQty)
                                    .FirstOrDefault() : 0
                        })
                        .ToList()
                    : new List<DeliveryItemDTO>()
            };
            return ServiceResult.Ok(result);
        }

        public async Task<ServiceResult> DeliveryFilters()
        {
            var fromBranches = await dbContext.Deliveries
                .Where(d => d.FromBranch != null)
                .Select(d => d.FromBranch)
                .Distinct()
                .ToListAsync();

            var toBranches = await dbContext.Deliveries
                .Where(d => d.ToBranch != null)
                .Select(d => d.ToBranch)
                .Distinct()
                .ToListAsync();

            var status = await dbContext.Deliveries
                .Where(d => d.DeliveryStatus != null)
                .Select(d => d.DeliveryStatus)
                .Distinct()
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                FromBranches = fromBranches,
                ToBranches = toBranches,
                Status = status
            });
        }
    }
}
