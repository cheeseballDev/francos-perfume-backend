using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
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
        public AuditLogController(DatabaseContext dbContext, AuditLogListDisplayService auditLogDisplayService)
        {
            this.dbContext = dbContext;
            this.auditLogDisplayService = auditLogDisplayService;
        }

        [HttpGet("displayAuditLogs")]
        public async Task<IActionResult> DisplayAuditLogs([FromQuery] AuditLogFilterDTO filter)
        {
            var result = await auditLogDisplayService.DisplayAuditLog(filter);
            if (!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpGet("auditLogDetails/{id:int}")]
        public async Task<IActionResult> AuditLogDetails(int id)
        {
            var claims = new ClaimsGetter(User);
            var result = await auditLogDisplayService.AuditLogDetails(id);

            if (!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(new { message = result.Message });
        }

        [AllowAnonymous]
        [HttpGet("auditLogFilters")]
        public async Task<IActionResult> AuditLogFilters()
        {
            var result = await auditLogDisplayService.AuditLogFilters();
            if (!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(result.Data);
        }
    }
}