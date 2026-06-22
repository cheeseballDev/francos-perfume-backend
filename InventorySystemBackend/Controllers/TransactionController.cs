using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.TransactionDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.ArchivingServices;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
using InventorySystemBackend.Services.TransactionServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace InventorySystemBackend.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/Transaction")]
    public class TransactionController : ControllerBase
    {
        private readonly DatabaseContext dbContext;
        private readonly TransactionListDisplayService transactionDisplayService;

        public TransactionController(DatabaseContext dbContext, TransactionListDisplayService transactionDisplayService)
        {
            this.dbContext = dbContext;
            this.transactionDisplayService = transactionDisplayService;
        }

        [HttpGet("displayTransactions")]
        public async Task<IActionResult> DisplayTransactions([FromQuery] TransactionFilterDTO filter)
        {
            var claims = new ClaimsGetter(User);

            var result = await transactionDisplayService.DisplayTransactions(filter, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpGet("generatePDF")]
        public async Task<IActionResult> GenerateTransactionPDF([FromQuery] TransactionFilterDTO filter)
        {
            var claims = new ClaimsGetter(User);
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

            var currentDate = DateTime.Now.ToString("yyyy-MM-dd");
            var document = new TransactionsDocument(data);
            var pdfBytes = document.GeneratePdf();

            return File(pdfBytes, "application/pdf", $"transaction list {currentDate}.pdf");
        }
    }
}