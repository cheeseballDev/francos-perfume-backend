using DocumentFormat.OpenXml.Office2010.Excel;
using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs;
using InventorySystemBackend.DTOs.DiscountDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.DiscountServices;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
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

        public DiscountController(DatabaseContext dbContext, DiscountListDisplayService discountListDisplayService, DiscountCreationService discountCreationService, DiscountUpdateService discountUpdateService)
        {
            this.dbContext = dbContext;
            this.discountListDisplayService = discountListDisplayService;
            this.discountCreationService = discountCreationService;
            this.discountUpdateService = discountUpdateService;
        }

        [HttpGet("")]
        public async Task<IActionResult> GetDiscounts([FromQuery] DiscountFilterDTO filter)
        {
            var result = await discountListDisplayService.DisplayDiscounts(filter);
            if (!result.Success)
                return BadRequest(new { message = result.Message });

            return Ok(new { message = result.Message });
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

        [HttpPost("add")]
        public async Task<IActionResult> AddDiscount([FromBody] AddDiscountDTO dto)
        {
            var claims = new ClaimsGetter(User);

            var result = await discountCreationService.AddDiscountAsync(dto, claims);

            if (!result.Success)
                return BadRequest(new { message = result.Message });

            return Ok(new { message = result.Message });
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
    }
}
