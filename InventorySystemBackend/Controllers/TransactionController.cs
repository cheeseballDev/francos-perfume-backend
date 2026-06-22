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
            var query = dbContext.SalesOrders.AsQueryable();

            if (userRole != "ADMIN" && userRole != "OWNER")
            {
                query = query.Where(so => so.branch_id == userBranchId);
            }

            var transactionList = await query
                .OrderByDescending(so => so.sales_timestamp)
                .Skip((filter.page - 1) * filter.pageSize)
                .Take(filter.pageSize)
                .Select(so => new
                {
                    so.sales_order_display_id,
                    so.sales_timestamp,
                    amount = so.total_amount,
                    employee = so.Employee != null ? so.Employee.employee_full_name : "Unknown Staff",
                    items = so.Items.Select(i => new
                    {
                        name = i.Products.product_name,
                        qty = i.quantity
                    }).ToList()
                })
                .ToListAsync();

            var transactionRow = transactionList.Select(x => new DisplayTransactionDTO
            {
                sales_order_id = x.sales_order_display_id ?? "UNKNOWN",
                processed_by = x.employee ?? "Unknown",
                transaction_date = x.sales_timestamp,
                amount = x.amount,
                discount_name = i.Payments.FirstOrDefault()?.discount_name ?? "N/A",
                product_list = x.items.Select(i => new TransactionItemDTO
                {
                    product_name = i.name ?? "Unknown Item",
                    qty = i.qty
                }).ToList()
            }).ToList();

            var currentDate = DateTime.Now.ToString("yyyy-MM-dd");
            var document = new TransactionsDocument(transactionRow);
            var pdfBytes = document.GeneratePdf();

            return File(pdfBytes, "application/pdf", $"transaction list {currentDate}.pdf");
        }
    }
}