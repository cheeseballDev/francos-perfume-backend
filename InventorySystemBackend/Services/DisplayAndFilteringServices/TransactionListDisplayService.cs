using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.DTOs.TransactionDTOs;
using InventorySystemBackend.Services.TransactionServices;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;

namespace InventorySystemBackend.Services.DisplayAndFilteringServices
{
    public class TransactionListDisplayService
    {
        private readonly DatabaseContext dbContext;

        public TransactionListDisplayService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<byte[]> GenerateTransactionPDF (TransactionFilterDTO filter, ClaimsGetter claims)
        {
            var role = claims.Role;
            var userBranchId = int.Parse(claims.BranchId);
            var query = dbContext.SalesOrders
                .Include(i => i.Employee)
                .Include(i => i.Items)
                    .ThenInclude(i => i.Products)
            .AsQueryable();

            if (!role.Equals("admin", StringComparison.OrdinalIgnoreCase) && !role.Equals("owner", StringComparison.OrdinalIgnoreCase))
            {
                query = query.Where(so => so.BranchId == userBranchId);
            }

            var transactions = await query
                .OrderByDescending(i => i.SalesTimestamp)
                .Skip((filter.PageCount - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            var data = transactions.Select(i => new DisplayTransactionDTO
            {
                SalesOrderId = i.SalesOrderDisplayId ?? "Unknown",
                ProcessedBy = i.Employee?.LastName ?? "Unknown",
                TransactionDate = i.SalesTimestamp,
                Amount = i.TotalAmount,
                DiscountName = i.Payments.FirstOrDefault()?.DiscountName ?? "N/A",
                ProductList = i.Items.Select(item => new TransactionItemDTO
                {
                    ProductName = item.Products?.ProductName ?? "Unknown",
                    Qty = item.Quantity
                }).ToList()
            }).ToList();

            var document = new TransactionsDocument(data);
            return document.GeneratePdf();
        }

        public async Task<ServiceResult> DisplayTransactions(TransactionFilterDTO filter, ClaimsGetter claims)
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

            if (!string.IsNullOrEmpty(filter.Search))
            {
                query = query.Where(i =>
                    EF.Functions.Like(i.SalesOrderDisplayId, $"%{filter.Search}%") ||
                    EF.Functions.Like(String.Concat(i.Employee.LastName, ", ", i.Employee.LastName), $"%{filter.Search}%"));
            }

            if (filter.FromDate.HasValue)
            {
                query = query.Where(i => i.SalesTimestamp >= filter.FromDate.Value);
            }

            if (filter.ToDate.HasValue)
            {
                query = query.Where(i => i.SalesTimestamp <= filter.ToDate.Value);
            }

            if (filter.ProcessedBy.HasValue)
            {
                query = query.Where(i => i.Employee.EmployeeId == filter.ProcessedBy.Value);
            }

            var totalTransactions = await query.CountAsync();
            var totalTransactionPages = (int)Math.Ceiling(totalTransactions / (double)filter.PageSize);

            var transactions = await query
                .OrderByDescending(i => i.SalesTimestamp)
                .Skip((filter.PageCount - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            var data = transactions.Select(i => new DisplayTransactionDTO
            {
                SalesOrderId = i.SalesOrderDisplayId ?? "Unknown",
                ProcessedBy = String.Concat(i.Employee.LastName, ", ", i.Employee.LastName) ?? "Unknown",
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
                ProductList = i.Items.Select(item => new TransactionItemDTO
                {
                    ProductName = item.Products?.ProductName ?? "Unknown",
                    Qty = item.Quantity
                }).ToList()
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
    }
}