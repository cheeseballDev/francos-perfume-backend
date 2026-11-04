using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.DTOs.TransactionDTOs;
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
        private readonly TransactionAnalyzationService branchComparisonService;

        public TransactionController(DatabaseContext dbContext, 
            TransactionListDisplayService transactionDisplayService, 
            TransactionExportService transactionExportService, 
            TransactionImportService transactionImportService,
            TransactionAnalyzationService branchComparisonService)
        {
            this.dbContext = dbContext;
            this.transactionDisplayService = transactionDisplayService;
            this.transactionExportService = transactionExportService;
            this.transactionImportService = transactionImportService;
            this.branchComparisonService = branchComparisonService;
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
        public async Task<IActionResult> GenerateTransactionPDF([FromQuery]TransactionFilterDTO dto)
        {
            var claims = new ClaimsGetter(User);
            var pdfBytes = await transactionExportService.GenerateTransactionPDF(claims, dto);
            return File(pdfBytes, "application/pdf", $"transaction list {FilipinoTime.NowPh:dd-MM-yyyy}.pdf");
        }

        [AllowAnonymous]
        [HttpGet("excel")]
        public async Task<IActionResult> GenerateTransactionXlsx([FromQuery] TransactionFilterDTO filter)
        {
            var claims = new ClaimsGetter(User);
            var excelBytes = await transactionExportService.GenerateTransactionXlsx(claims, filter);

            if(excelBytes == null)
                return BadRequest("Failed to export transactions to Excel");

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Transaction List {FilipinoTime.NowPh:dd-MM-yyyy}.xlsx");
        }

        [HttpPost("excel")]
        public async Task<IActionResult> ImportTransactions(IFormFile file)
        {
            var claims = new ClaimsGetter(User);
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "No file uploaded.", errors = new List<string>() });

            var result = await transactionImportService.ImportTransactions(file, claims);

            if (result.Errors.Any())
                return BadRequest(new { message = "Nothing was imported. Fix these rows and upload the file again.", errors = result.Errors });

            return Ok(new
            {
                message = $"{result.Created} new sale(s) imported, {result.Skipped} already in the system and skipped.",
                created = result.Created,
                skipped = result.Skipped
            });
        }

        [HttpGet("filters")]
        public async Task<IActionResult> TransactionFilters()
        {
            var claims = new ClaimsGetter(User);
            var result = await transactionDisplayService.TransactionFilters(claims);
            if (!result.Success)
                return BadRequest(result.Message);
            return Ok(result.Data);
        }

        [HttpGet("compare-branches")]
        public async Task<IActionResult> CompareBranches([FromQuery] BranchTransactionQuery dto)
        {
            var claims = new ClaimsGetter(User);
            var result = await branchComparisonService.CompareBranchesAsync(dto, claims);

            if (!result.Success)
                return BadRequest(result.Message);
            return Ok(result.Data);
        }

        [HttpGet("sales-report")]
        public async Task<IActionResult> GetSalesReport([FromQuery] BranchTransactionQuery dto)
        {
            var claims = new ClaimsGetter(User);
            var result = await branchComparisonService.GetSalesReportAsync(dto, claims);
            if (!result.Success)
                return BadRequest(result.Message);
            return Ok(result.Data);
        }

        [HttpGet("sales-report-export-xslx")]
        public async Task<IActionResult> GetSalesReportXlsx([FromQuery] BranchTransactionQuery dto)
        {
            var claims = new ClaimsGetter(User);
            var excelBytes = await transactionExportService.GenerateTop10TransactionXlsx(claims, dto);
            if (excelBytes == null)
                return BadRequest("Failed to export top 10 sales list to Excel");
            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"top 10 sales list {FilipinoTime.NowPh:dd-MM-yyyy}.xlsx");
        }

        [HttpGet("excel/template")]
        public async Task<IActionResult> GetImportTemplate()
        {
            var claims = new ClaimsGetter(User);
            var bytes = await transactionExportService.GenerateImportTemplate(claims);
            return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Offline Sales Template {FilipinoTime.NowPh:dd-MM-yyyy}.xlsx");
        }

    }
}