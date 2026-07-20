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
            var role = claims.role;
            var userBranchId = int.Parse(claims.branchId);
            var query = dbContext.SalesOrders
                .Include(i => i.Employee)
                .Include(i => i.Items)
                    .ThenInclude(i => i.Products)
                .AsQueryable();

            if (!string.Equals(role, "admin", StringComparison.OrdinalIgnoreCase) && !string.Equals(role, "owner", StringComparison.OrdinalIgnoreCase))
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
                ProcessedBy = i.Employee?.EmployeeFullName ?? "Unknown",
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

            if (claims.role != "ADMIN" && claims.role != "OWNER")
            {
                query = query.Where(i => i.BranchId == Convert.ToInt32(claims.branchId));
            }

            if (!string.IsNullOrEmpty(filter.Search))
            {
                query = query.Where(i =>
                    EF.Functions.Like(i.SalesOrderDisplayId, $"%{filter.Search}%") ||
                    EF.Functions.Like(i.Employee.EmployeeFullName, $"%{filter.Search}%"));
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
                ProcessedBy = i.Employee?.EmployeeFullName ?? "Unknown",
                TransactionDate = i.SalesTimestamp,
                Amount = i.TotalAmount,
                DiscountName = i.Payments.FirstOrDefault()?.DiscountName ?? "N/A",
                PaymentMethod = i.Payments.FirstOrDefault()?.PaymentMethod ?? "N/A",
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