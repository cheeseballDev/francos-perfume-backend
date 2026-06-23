using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.AuditLogDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.ArchivingServices;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
using InventorySystemBackend.Services.InventoryServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Data;
using System.Security.Claims;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
using static System.Net.WebRequestMethods;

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

        [HttpGet("displayAuditLogDetails/{id:int}")]
        public async Task<IActionResult> AuditLogDetails(int id)
        {
            var claims = new ClaimsGetter(User);
            var result = await auditLogDisplayService.AuditLogDetails(id);

            if (!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(new { message = result.Message });
        }
    }
}