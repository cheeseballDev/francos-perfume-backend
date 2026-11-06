using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
using InventorySystemBackend.Services.AuditLogServices;
using InventorySystemBackend.Services.TransactionServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InventorySystemBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AuditLogController : ControllerBase
    {
        private readonly DatabaseContext dbContext;
        private readonly AuditLogListDisplayService auditLogDisplayService;
        private readonly AuditLogExportService auditLogExportService;
        public AuditLogController(DatabaseContext dbContext, AuditLogListDisplayService auditLogDisplayService, AuditLogExportService auditLogExportService)
        {
            this.dbContext = dbContext;
            this.auditLogDisplayService = auditLogDisplayService;
            this.auditLogExportService = auditLogExportService;
        }

        [HttpGet("")]
        public async Task<IActionResult> DisplayAuditLogs([FromQuery] AuditLogFilterDTO filter)
        {
            ClaimsGetter claims = new ClaimsGetter(User);
            var result = await auditLogDisplayService.DisplayAuditLog(filter, claims);
            if (!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> AuditLogDetails(int id)
        {
            var claims = new ClaimsGetter(User);
            var result = await auditLogDisplayService.AuditLogDetails(id);

            if (!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(new { message = result.Message });
        }

        [AllowAnonymous]
        [HttpGet("filters")]
        public async Task<IActionResult> AuditLogFilters()
        {
            var result = await auditLogDisplayService.AuditLogFilters();
            if (!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(result.Data);
        }

        //add claims as a parameter at deployment, I dont want to login everytime I want to test this shit

        //remove AllowAnonymous at deployment
        [AllowAnonymous]
        [HttpGet("pdf")]
        public async Task<IActionResult> GenerateAuditLogPDF([FromQuery] AuditLogFilterDTO filter)
        {
            var claims = new ClaimsGetter(User);
            var pdfBytes = await auditLogExportService.GenerateAuditLogPDF(claims, filter);
            return File(pdfBytes, "application/pdf", $"audit log list {FilipinoTime.NowPh:dd-MM-yyyy}.pdf");
        }

        //remove AllowAnonymous at deployment
        [AllowAnonymous]
        [HttpGet("excel")]
        public async Task<IActionResult> GenerateAuditLogXlsx([FromQuery] AuditLogFilterDTO filter)
        {
            var claims = new ClaimsGetter(User);
            var excelBytes = await auditLogExportService.GenerateAuditLogXlsx(claims, filter);

            if (excelBytes == null)
                return BadRequest("Failed to export audit logs to Excel");

            return File(excelBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"Audit Log List {FilipinoTime.NowPh:dd-MM-yyyy}.xlsx");
        }
    }
}