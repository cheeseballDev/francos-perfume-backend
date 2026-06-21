using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.DTOs.AuditLogDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services.ArchivingServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Security.Claims;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
using static System.Net.WebRequestMethods;
using InventorySystemBackend.Services.DisplayAndFilteringServices;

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

        [HttpGet("displayAll")]
        public async Task<IActionResult> DisplayAuditLogs([FromQuery] AuditLogFilterDTO filter)
        {
            var result = await auditLogDisplayService.DisplayAuditLog(filter);
            return Ok(result.Data);
        }

        [HttpGet("displayOneAuditLog")]
        public async Task<IActionResult> AuditLogDetails(int id)
        {
            var displayAuditLog = await dbContext.AuditLogs
                .Where(i => i.log_id == id)
                .Select(i => new AuditLogDisplayDTO
                {
                    log_id = i.log_id,
                    log_display_id = i.log_display_id,
                    employee_display_id = i.employee_display_id,
                    branch_display_id = i.branch_display_id,
                    log_action = i.log_action,
                    log_module = i.log_module,
                    log_timestamp = i.log_timestamp
                })
                .FirstOrDefaultAsync();
            if (displayAuditLog == null)
            {
                return NotFound(new { message = "Audit Log not found" });
            }
            return Ok(displayAuditLog);
        }
    }
}