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

            if (role.ToLower() != "admin" && role.ToLower() != "owner")
            {
                query = query.Where(so => so.branch_id == userBranchId);
            }

            var transactions = await query
                .OrderByDescending(i => i.sales_timestamp)
                .Skip((filter.PageCount - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            var data = transactions.Select(i => new DisplayTransactionDTO
            {
                sales_order_id = i.sales_order_display_id ?? "Unknown",
                processed_by = i.Employee?.employee_full_name ?? "Unknown",
                transaction_date = i.sales_timestamp,
                amount = i.total_amount,
                discount_name = i.Payments.FirstOrDefault()?.discount_name ?? "N/A",
                product_list = i.Items.Select(item => new TransactionItemDTO
                {
                    product_name = item.Products?.product_name ?? "Unknown",
                    qty = item.quantity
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
                query = query.Where(i => i.branch_id == Convert.ToInt32(claims.branchId));
            }

            if (!string.IsNullOrEmpty(filter.Search))
            {
                query = query.Where(i =>
                    EF.Functions.Like(i.sales_order_display_id, $"%{filter.Search}%") ||
                    EF.Functions.Like(i.Employee.employee_full_name, $"%{filter.Search}%"));
            }

            if (filter.FromDate.HasValue)
            {
                query = query.Where(i => i.sales_timestamp >= filter.FromDate.Value);
            }

            if (filter.ToDate.HasValue)
            {
                query = query.Where(i => i.sales_timestamp <= filter.ToDate.Value);
            }

            if (filter.ProcessedBy.HasValue)
            {
                query = query.Where(i => i.Employee.employee_id == filter.ProcessedBy.Value);
            }

            var totalTransactions = await query.CountAsync();
            var totalTransactionPages = (int)Math.Ceiling(totalTransactions / (double)filter.PageSize);

            var transactions = await query
                .OrderByDescending(i => i.sales_timestamp)
                .Skip((filter.PageCount - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            var data = transactions.Select(i => new DisplayTransactionDTO
            {
                sales_order_id = i.sales_order_display_id ?? "Unknown",
                processed_by = i.Employee?.employee_full_name ?? "Unknown",
                transaction_date = i.sales_timestamp,
                amount = i.total_amount,
                discount_name = i.Payments.FirstOrDefault()?.discount_name ?? "N/A",
                product_list = i.Items.Select(item => new TransactionItemDTO
                {
                    product_name = item.Products?.product_name ?? "Unknown",
                    qty = item.quantity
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