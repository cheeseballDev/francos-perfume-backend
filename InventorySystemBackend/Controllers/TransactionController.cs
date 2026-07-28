using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
using InventorySystemBackend.Services.TransactionServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;


namespace InventorySystemBackend.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/Transaction")]
    public class TransactionController : ControllerBase
    {
        private readonly DatabaseContext dbContext;
        private readonly TransactionListDisplayService transactionDisplayService;
        private readonly ExportTransactionService exportTransactionService;

        public TransactionController(DatabaseContext dbContext, TransactionListDisplayService transactionDisplayService, ExportTransactionService exportTransactionService)
        {
            this.dbContext = dbContext;
            this.transactionDisplayService = transactionDisplayService;
            this.exportTransactionService = exportTransactionService;
        }

        [HttpGet("")]
        public async Task<IActionResult> DisplayTransactions([FromQuery] TransactionFilterDTO filter)
        {
            var claims = new ClaimsGetter(User);
            var result = await transactionDisplayService.DisplayTransactions(filter, claims);

            if (!result.Success)
                return BadRequest(result.Message);
            return Ok(result.Data);
        }


        //add claims as a parameter at deployment, I dont want to login everytime I want to test this shit

        //remove AllowAnonymous at deployment
        [AllowAnonymous]
        [HttpGet("pdf")]
        public async Task<IActionResult> GenerateTransactionPDF()
        {
            //var claims = new ClaimsGetter(User);
            var pdfBytes = await exportTransactionService.GenerateTransactionPDF();
            return File(pdfBytes, "application/pdf", $"transaction list {DateTime.Now:dd-MM-yyyy}.pdf");
        }

        //remove AllowAnonymous at deployment
        [AllowAnonymous]
        [HttpGet("exportExcel")]
        public async Task<IActionResult> ExportTransactionsToExcel()
        {
            //var claims = new ClaimsGetter(User);
            var excelBytes = await exportTransactionService.GenerateTransactionXlsx();

            if(excelBytes == null)
                return BadRequest("Failed to export transactions to Excel");

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Transaction List {DateTime.Now:dd-MM-yyyy}.xlsx");
        }
    }
}