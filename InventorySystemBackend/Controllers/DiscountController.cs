using DocumentFormat.OpenXml.Office2010.Excel;
using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs;
using InventorySystemBackend.DTOs.DiscountDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.DiscountServices;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
using InventorySystemBackend.Services.EmployeeServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
using static System.Net.WebRequestMethods;

namespace InventorySystemBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DiscountController : ControllerBase
    {
        private readonly DatabaseContext dbContext;
        private readonly DiscountListDisplayService discountListDisplayService;
        private readonly DiscountCreationService discountCreationService;
        private readonly DiscountUpdateService discountUpdateService;
        private readonly DiscountDeletionService discountDeletionService;

        public DiscountController(DatabaseContext dbContext, DiscountListDisplayService discountListDisplayService, DiscountCreationService discountCreationService, DiscountUpdateService discountUpdateService, DiscountDeletionService discountDeletionService)
        {
            this.dbContext = dbContext;
            this.discountListDisplayService = discountListDisplayService;
            this.discountCreationService = discountCreationService;
            this.discountUpdateService = discountUpdateService;
            this.discountDeletionService = discountDeletionService;
        }

        [HttpGet("")]
        public async Task<IActionResult> GetDiscounts([FromQuery] DiscountFilterDTO filter)
        {
            var result = await discountListDisplayService.DisplayDiscounts(filter);

            if (!result.Success)
                return BadRequest(new { message = result.Message });

            return Ok(result.Data);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> DiscountDetails(int id)
        {
            var result = await discountListDisplayService.DisplayDiscountDetails(id);

            if (!result.Success)
                return NotFound(new { message = result.Message });

            return Ok(result.Data);
        }

        [HttpPatch("{id:int}")]
        public async Task<IActionResult> UpdateDiscount(int id, [FromBody] UpdateDiscountDTO dto)
        {
            var claims = new ClaimsGetter(User);
            var result = await discountUpdateService.UpdateDiscountAsync(id, dto, claims);

            if (!result.Success)
                return NotFound(new { message = result.Message });

            return Ok(result.Data);
        }

        [HttpPost("")]
        public async Task<IActionResult> AddDiscount([FromBody] AddDiscountDTO dto)
        {
            var claims = new ClaimsGetter(User);

            var result = await discountCreationService.AddDiscountAsync(dto, claims);

            if (!result.Success)
                return BadRequest(new { message = result.Message });

            return Ok(new { message = result.Message });
        }

        [HttpPatch("status/{id:int}")]
        public async Task<IActionResult> ToggleDiscountStatus(int id)
        {
            var claims = new ClaimsGetter(User);
            var result = await discountUpdateService.ToggleDiscountStatus(id, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [AllowAnonymous]
        [HttpGet("filters")]
        public async Task<IActionResult> GetDiscountFilters()
        {
            var result = await discountListDisplayService.DiscountFilters();
            if (!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> DeleteDiscount(int id)
        {
            var claims = new ClaimsGetter(User);
            var result = await discountDeletionService.DeleteDiscountAsync(id, claims);

            if (!result.Success)
                return BadRequest(new { message = result.Message });

            return Ok(new { message = result.Message });
        }
    }
}
