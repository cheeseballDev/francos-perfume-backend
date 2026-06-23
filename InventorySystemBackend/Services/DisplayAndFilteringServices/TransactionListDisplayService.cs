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
            var userRole = claims.role;
            var userBranchId = int.Parse(claims.branchId);
            var query = dbContext.SalesOrders
                .Include(i => i.Employee)
                .Include(i => i.Items)
                    .ThenInclude(i => i.Products)
                .AsQueryable();

            if (userRole != "ADMIN" && userRole != "OWNER")
            {
                query = query.Where(so => so.branch_id == userBranchId);
            }

            var transactions = await query
                .OrderByDescending(i => i.sales_timestamp)
                .Skip((filter.page - 1) * filter.pageSize)
                .Take(filter.pageSize)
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

            if (!string.IsNullOrEmpty(filter.search))
            {
                query = query.Where(i =>
                    EF.Functions.Like(i.sales_order_display_id, $"%{filter.search}%") ||
                    EF.Functions.Like(i.Employee.employee_full_name, $"%{filter.search}%"));
            }

            if (filter.fromDate.HasValue)
            {
                query = query.Where(i => i.sales_timestamp >= filter.fromDate.Value);
            }

            if (filter.toDate.HasValue)
            {
                query = query.Where(i => i.sales_timestamp <= filter.toDate.Value);
            }

            if (!string.IsNullOrEmpty(filter.processedBy))
            {
                query = query.Where(i => i.Employee.employee_full_name.Contains(filter.processedBy));
            }

            var totalTransactions = await query.CountAsync();
            var totalTransactionPages = (int)Math.Ceiling(totalTransactions / (double)filter.pageSize);

            var transactions = await query
                .OrderByDescending(i => i.sales_timestamp)
                .Skip((filter.page - 1) * filter.pageSize)
                .Take(filter.pageSize)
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
                filter.page,
                filter.pageSize,
                data
            });
        }
    }
}