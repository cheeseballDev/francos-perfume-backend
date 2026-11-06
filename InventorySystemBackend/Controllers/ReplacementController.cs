using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.DTOs.ReplacementDTOs;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.ReplacementServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InventorySystemBackend.Controllers
{
    [ApiController]
    [Route("api/Replacement")]
    public class ReplacementController : ControllerBase
    {
        private readonly ReplacementService replacementService;

        public ReplacementController(ReplacementService replacementService)
        {
            this.replacementService = replacementService;
        }

        [HttpGet("")]
        public async Task<IActionResult> GetReplacements([FromQuery] ReplacementFilterDTO filter)
        {
            var result = await replacementService.GetReplacements(filter, new ClaimsGetter(User));
            if (!result.Success) return BadRequest(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpGet("filters")]
        public async Task<IActionResult> GetFilters()
        {
            var result = await replacementService.GetFilters(new ClaimsGetter(User));
            if (!result.Success) return BadRequest(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpGet("sale/{salesOrderDisplayId}")]
        public async Task<IActionResult> LookupSale(string salesOrderDisplayId)
        {
            var result = await replacementService.LookupSale(salesOrderDisplayId, new ClaimsGetter(User));
            if (!result.Success) return BadRequest(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpGet("products/{branchId:int}")]
        public async Task<IActionResult> GetReplacementProducts(int branchId)
        {
            var result = await replacementService.GetReplacementProducts(branchId, new ClaimsGetter(User));
            if (!result.Success) return BadRequest(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpPost("")]
        public async Task<IActionResult> ProcessReplacement([FromBody] CreateReplacementDTO dto)
        {
            var result = await replacementService.ProcessReplacement(dto, new ClaimsGetter(User));
            if (!result.Success) return BadRequest(new { message = result.Message });
            return Ok(result.Data);
        }
    }
}
