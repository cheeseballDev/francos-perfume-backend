using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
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
            var pdfBytes = await transactionDisplayService.GenerateTransactionPDF(filter, claims);
            return File(pdfBytes, "application/pdf", $"transaction list {DateTime.Now:dd-MM-yyyy}.pdf");
        }
    }
}