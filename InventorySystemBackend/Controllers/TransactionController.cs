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
        private readonly TransactionExportService transactionExportService;
        private readonly TransactionImportService transactionImportService;

        public TransactionController(DatabaseContext dbContext, TransactionListDisplayService transactionDisplayService, TransactionExportService transactionExportService, TransactionImportService transactionImportService)
        {
            this.dbContext = dbContext;
            this.transactionDisplayService = transactionDisplayService;
            this.transactionExportService = transactionExportService;
            this.transactionImportService = transactionImportService;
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

        [HttpGet("{id:int}")]       
        public async Task<IActionResult> DisplayTransactionDetails(int id)
        {
            var claims = new ClaimsGetter(User);
            var result = await transactionDisplayService.DisplayTransactionDetails(id, claims);

            if (!result.Success)
                return BadRequest(result.Message);
            return Ok(result.Data);
        }

        //add claims as a parameter at deployment, I dont want to login everytime I want to test this shit

        //remove AllowAnonymous at deployment
        [AllowAnonymous]
        [HttpGet("pdf")]
        public async Task<IActionResult> GenerateTransactionPDF(TransactionFilterDTO dto)
        {
            var claims = new ClaimsGetter(User);
            var pdfBytes = await transactionExportService.GenerateTransactionPDF(claims, dto);
            return File(pdfBytes, "application/pdf", $"transaction list {DateTime.Now:dd-MM-yyyy}.pdf");
        }

        //remove AllowAnonymous at deployment
        [AllowAnonymous]
        [HttpGet("excel")]
        public async Task<IActionResult> GenerateTransactionXlsx([FromQuery] TransactionFilterDTO filter)
        {
            var claims = new ClaimsGetter(User);
            var excelBytes = await transactionExportService.GenerateTransactionXlsx(claims, filter);

            if(excelBytes == null)
                return BadRequest("Failed to export transactions to Excel");

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Transaction List {DateTime.Now:dd-MM-yyyy}.xlsx");
        }

        [AllowAnonymous]
        [HttpPost("excel")]
        public async Task<IActionResult> ImportTransactions(IFormFile file)
        {
            var claims = new ClaimsGetter(User);
            if (file == null || file.Length == 0)
                return BadRequest("No file uploaded.");

            await transactionImportService.ImportTransactions(file, claims);

            return Ok("Transactions imported successfully.");
        }

        [AllowAnonymous]
        [HttpGet("filters")]
        public async Task<IActionResult> TransactionFilters()
        {
            var result = await transactionDisplayService.TransactionFilters();
            if (!result.Success)
                return BadRequest(result.Message);
            return Ok(result.Data);
        }
    }
}