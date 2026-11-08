using ClosedXML.Excel;
using DocumentFormat.OpenXml.Spreadsheet;
using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.DTOs.TransactionDTOs;
using InventorySystemBackend.Services.TransactionServices;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using System.Security.Claims;

namespace InventorySystemBackend.Services.DisplayAndFilteringServices
{
    public class TransactionListDisplayService
    {
        private readonly DatabaseContext dbContext;

        public TransactionListDisplayService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> DisplayTransactions(TransactionFilterDTO filter, ClaimsGetter claims)
        {
            var query = dbContext.SalesOrders
                .AsNoTracking()
                .Include(i => i.Employee)
                .Include(i => i.Items)
                    .ThenInclude(i => i.Products)
                .AsQueryable();

            if (claims.Role.ToUpper() != "ADMIN" && claims.Role.ToUpper() != "OWNER")
            {
                query = query.Where(i => i.BranchId == Convert.ToInt32(claims.BranchId));
            }

            if (claims.Role.ToUpper() == "STAFF")
            {
                var todayStart = FilipinoTime.StartOfDayUtc(FilipinoTime.NowPh);
                var todayEnd = FilipinoTime.EndOfDayUtc(FilipinoTime.NowPh);
                query = query.Where(i => i.SalesTimestamp >= todayStart && i.SalesTimestamp <= todayEnd);
            }

            if (!string.IsNullOrEmpty(filter.Search))
            {
                query = query.Where(i =>
                    EF.Functions.ILike(i.SalesOrderDisplayId, $"%{filter.Search}%") ||
                    EF.Functions.ILike(String.Concat(i.Employee.LastName, ", ", i.Employee.FirstName), $"%{filter.Search}%") ||
                    EF.Functions.ILike(i.Items
                        .Where(item => item.Products != null)
                        .Select(item => item.Products.ProductName)
                        .FirstOrDefault() ?? "", $"%{filter.Search}%") ||
                    EF.Functions.ILike(dbContext.Payments
                        .Where(p => p.SalesOrderId == i.SalesOrderId)
                        .Select(p => p.PaymentMethod)
                        .FirstOrDefault() ?? "", $"%{filter.Search}%") ||
                    EF.Functions.ILike(dbContext.Discounts
                        .Where(d => d.DiscountName == dbContext.Payments
                            .Where(p => p.SalesOrderId == i.SalesOrderId)
                            .Select(p => p.DiscountName)
                            .FirstOrDefault())
                        .Select(d => d.DiscountName)
                        .FirstOrDefault() ?? "", $"%{filter.Search}%") ||
                    EF.Functions.ILike(dbContext.Branches
                        .Where(b => b.BranchId == i.BranchId)
                        .Select(b => b.BranchLocation)
                        .FirstOrDefault() ?? "", $"%{filter.Search}%"));
            }

            if (filter.FromDate.HasValue)
            {
                var fromDate = FilipinoTime.StartOfDayUtc(filter.FromDate.Value);

                query = query.Where(i => i.SalesTimestamp >= fromDate);
            }

            if (filter.ToDate.HasValue)
            {
                var toDate = FilipinoTime.EndOfDayUtc(filter.ToDate.Value);

                query = query.Where(i => i.SalesTimestamp <= toDate);
            }

            if (filter.ProcessedBy.HasValue)
            {
                query = query.Where(i => i.Employee.EmployeeId == filter.ProcessedBy.Value);
            }

            if(!string.IsNullOrEmpty(filter.Branches))
            {
                query = query.Where(i => dbContext.Branches
                    .Where(b => b.BranchLocation == filter.Branches)
                    .Select(b => b.BranchId)
                    .Contains(i.BranchId));
            }

            if(!string.IsNullOrEmpty(filter.Products))
            {
                query = query.Where(i => i.Items
                    .Any(item => item.Products != null && item.Products.ProductName == filter.Products));
            }

            if (filter.Employees?.Any() == true)
            {
                query = query.Where(i => filter.Employees.Contains(String.Concat(i.Employee.LastName, ", ", i.Employee.FirstName)));
            }

            if (!string.IsNullOrEmpty(filter.Discounts))
            {
                query = query.Where(i => dbContext.Payments
                    .Where(p => p.SalesOrderId == i.SalesOrderId)
                    .Select(p => p.DiscountName)
                    .Contains(filter.Discounts));
            }

            if(!string.IsNullOrEmpty(filter.PaymentMethods))
            {
                query = query.Where(i => dbContext.Payments
                    .Where(p => p.SalesOrderId == i.SalesOrderId)
                    .Select(p => p.PaymentMethod)
                    .Contains(filter.PaymentMethods));
            }

            if (!string.IsNullOrEmpty(filter.TransactionTypes))
            {
                var type = filter.TransactionTypes.Trim().ToUpper();

                if (type == "REPLACED")
                {
                    query = query.Where(i => dbContext.ProductReplacements.Any(r => r.SalesOrderId == i.SalesOrderId));
                }
                else if (type == "NOT REPLACED")
                {
                    query = query.Where(i => i.ReplacementsSalesOrderId == null
                        && !dbContext.ProductReplacements.Any(r => r.SalesOrderId == i.SalesOrderId));
                }
                else if (type == "UPGRADE PAYMENT")
                {
                    query = query.Where(i => i.ReplacementsSalesOrderId != null);
                }
            }

            var totalTransactions = await query.CountAsync();
            var totalTransactionPages = (int)Math.Ceiling(totalTransactions / (double)filter.PageSize);

            var transactions = await query
                .OrderByDescending(i => i.SalesTimestamp)
                .Skip((filter.PageCount - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            var pageIds = transactions.Select(t => t.SalesOrderId).ToList();

            var replacedIds = (await dbContext.ProductReplacements
                .Where(r => pageIds.Contains(r.SalesOrderId))
                .Select(r => r.SalesOrderId)
                .Distinct()
                .ToListAsync()).ToHashSet();

            var parentIds = transactions
                .Where(t => t.ReplacementsSalesOrderId != null)
                .Select(t => t.ReplacementsSalesOrderId!.Value)
                .Distinct()
                .ToList();

            var parentDisplayIds = await dbContext.SalesOrders
                .Where(s => parentIds.Contains(s.SalesOrderId))
                .ToDictionaryAsync(s => s.SalesOrderId, s => s.SalesOrderDisplayId ?? "");

            var data = transactions.Select(i => new DisplayTransactionDTO
            {
                SalesOrderId = i.SalesOrderId,
                SalesOrderDisplayId = i.SalesOrderDisplayId ?? "Unknown",
                ProcessedBy = String.Concat(i.Employee.LastName, ", ", i.Employee.FirstName) ?? "Unknown",
                TransactionDate = i.SalesTimestamp,
                Amount = i.TotalAmount,
                PaymentMethod = dbContext.Payments
                    .Where(p => p.SalesOrderId == i.SalesOrderId)
                    .Select(p => p.PaymentMethod)
                    .FirstOrDefault() ?? "Unknown",
                DiscountName = dbContext.Payments
                    .Where(p => p.SalesOrderId == i.SalesOrderId)
                    .Select(p => p.DiscountName)
                    .FirstOrDefault() ?? "N/A",
                BranchLocation = dbContext.Branches
                    .Where(b => b.BranchId == i.BranchId)
                    .Select(b => b.BranchLocation)
                    .FirstOrDefault() ?? "Unknown",
                ProductList = i.Items.Select(item => new TransactionItemDTO
                {
                    ProductName = item.Products?.ProductName ?? "Unknown",
                    Qty = item.Quantity
                }).ToList(),
                TransactionType = i.ReplacementsSalesOrderId != null
                    ? "UPGRADE PAYMENT"
                    : replacedIds.Contains(i.SalesOrderId) ? "REPLACED" : "NOT REPLACED",
                ReplacementsSalesOrderDisplayId = i.ReplacementsSalesOrderId != null
                    ? parentDisplayIds.GetValueOrDefault(i.ReplacementsSalesOrderId.Value)
                    : null
            }).ToList();

            return ServiceResult.Ok(new
            {
                totalTransactions,
                totalTransactionPages,
                filter.PageCount,
                filter.PageSize,
                data
            });
        }

        public async Task<ServiceResult> DisplayTransactionDetails(int id, ClaimsGetter claims)
        {
            var query = dbContext.SalesOrders
                .Include(i => i.Employee)
                .Include(i => i.Items)
                    .ThenInclude(i => i.Products)
                .AsQueryable();

            if (claims.Role.ToUpper() != "ADMIN" && claims.Role.ToUpper() != "OWNER")
            {
                query = query.Where(i => i.BranchId == Convert.ToInt32(claims.BranchId));
            }

            if (claims.Role.ToUpper() == "STAFF")
            {
                var todayStart = FilipinoTime.StartOfDayUtc(FilipinoTime.NowPh);
                var todayEnd = FilipinoTime.EndOfDayUtc(FilipinoTime.NowPh);
                query = query.Where(i => i.SalesTimestamp >= todayStart && i.SalesTimestamp <= todayEnd);
            }

            query = query.Where(i => i.SalesOrderId == id);

            var transaction = await query.FirstOrDefaultAsync();

            if (transaction == null)
                return ServiceResult.Fail("Transaction not found");

            var replacements = await dbContext.ProductReplacements
                .Where(r => r.SalesOrderId == transaction.SalesOrderId)
                .OrderBy(r => r.ReplacedAt)
                .Select(r => new TransactionReplacementDTO
                {
                    ReplacementDisplayId = r.ReplacementDisplayId ?? "",
                    OriginalProductName = r.OriginalProduct != null ? r.OriginalProduct.ProductName : "Unknown",
                    ReplacementProductName = r.ReplacementProduct != null ? r.ReplacementProduct.ProductName : "Unknown",
                    Quantity = r.Quantity,
                    PriceDifference = r.PriceDifference,
                    UpgradeSalesOrderDisplayId = r.UpgradeSalesOrder != null ? r.UpgradeSalesOrder.SalesOrderDisplayId : null,
                    Reason = r.Reason,
                    ReturnedItemAction = r.ReturnedItemAction,
                    ReplacedAt = r.ReplacedAt
                })
                .ToListAsync();

            var parentDisplayId = transaction.ReplacementsSalesOrderId == null
                ? null
                : await dbContext.SalesOrders
                    .Where(s => s.SalesOrderId == transaction.ReplacementsSalesOrderId)
                    .Select(s => s.SalesOrderDisplayId)
                    .FirstOrDefaultAsync();

            var data = new DisplayTransactionDTO
            {
                SalesOrderId = transaction.SalesOrderId,
                SalesOrderDisplayId = transaction.SalesOrderDisplayId ?? "Unknown",
                ProcessedBy = string.Concat(transaction.Employee.LastName, ", ", transaction.Employee.FirstName) ?? "Unknown",
                TransactionDate = transaction.SalesTimestamp,
                Amount = transaction.TotalAmount,
                PaymentMethod = await dbContext.Payments
                    .Where(p => p.SalesOrderId == transaction.SalesOrderId)
                    .Select(p => p.PaymentMethod)
                    .FirstOrDefaultAsync() ?? "Unknown",
                ReferenceNumber = await dbContext.Payments
                    .Where(p => p.SalesOrderId == transaction.SalesOrderId)
                    .Select(p => p.ReferenceNumber)
                    .FirstOrDefaultAsync() ?? "N/A",
                BranchLocation = dbContext.Branches
                    .Where(b => b.BranchId == transaction.BranchId)
                    .Select(b => b.BranchLocation)
                    .FirstOrDefault() ?? "Unknown",
                DiscountName = await dbContext.Payments
                    .Where(p => p.SalesOrderId == transaction.SalesOrderId)
                    .Select(p => p.DiscountName)
                    .FirstOrDefaultAsync() ?? "N/A",
                ProductList = transaction.Items.Select(item => new TransactionItemDTO
                {
                    ProductName = item.Products?.ProductName ?? "Unknown",
                    Qty = item.Quantity
                }).ToList(),
                TransactionType = transaction.ReplacementsSalesOrderId != null
                    ? "UPGRADE PAYMENT"
                    : replacements.Count > 0 ? "REPLACED" : "NOT REPLACED",
                ReplacementsSalesOrderDisplayId = parentDisplayId,
                Replacements = replacements
            };

            return ServiceResult.Ok(data);
        }

        public async Task<ServiceResult> TransactionFilters(ClaimsGetter claims)
        {
            var products = await dbContext.Products
                .Select(p => p.ProductName)
                .Where(name => name != null && name != "")
                .Distinct()
                .OrderBy(name => name)
                .ToListAsync();

            var employeesQuery = dbContext.EmployeeProfiles.AsQueryable();

            if (claims.Role.ToUpper() == "MANAGER")
            {
                employeesQuery = employeesQuery.Where(e => e.BranchId == Convert.ToInt32(claims.BranchId));
            }

            var employees = await employeesQuery
                .Select(e => string.Concat(e.LastName, ", ", e.FirstName))
                .Distinct()
                .OrderBy(name => name)
                .ToListAsync();

            var paymentMethods = await dbContext.Payments
                .Select(p => p.PaymentMethod)
                .Where(method => method != null && method != "")
                .Distinct()
                .OrderBy(method => method)
                .ToListAsync();

            var branches = await dbContext.Branches
                .Select(b => b.BranchLocation)
                .Where(location => location != null && location != "" && location != "WAREHOUSE")
                .Distinct()
                .OrderBy(location => location)
                .ToListAsync();

            var discounts = await dbContext.Payments
                .Select(p => p.DiscountName)
                .Where(discount => discount != null && discount != "")
                .Distinct()
                .OrderBy(discount => discount)
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                Products = products,
                Employees = employees,
                PaymentMethods = paymentMethods,
                Branches = branches,
                Discounts = discounts,
                TransactionTypes = new[] { "REPLACED", "NOT REPLACED", "UPGRADE PAYMENT" }
            });
        }
    }
}