using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs;
using InventorySystemBackend.DTOs.DiscountDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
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

        public DiscountController(DatabaseContext dbContext, DiscountListDisplayService discountListDisplayService)
        {
            this.dbContext = dbContext;
            this.discountListDisplayService = discountListDisplayService;
        }

        [HttpGet("displayAllDiscounts")]
        public async Task<IActionResult> GetDiscounts([FromBody] DiscountFilterDTO filter)
        {
            var result = await discountListDisplayService.DisplayDiscounts(filter);
            return Ok(result.Data);
        }

        [HttpPost("add")]
        public async Task<IActionResult> AddDiscount(AddDiscountDTO dto)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var claims = new ClaimsGetter(User);
                var role = claims.role;
                var user = claims.employeeDisplayId;
                var userBranch = claims.branchDisplayId;
                var branch_id = int.Parse(claims.branchId);

                if (dto.discount_amount < 0 || dto.discount_percent < 0)
                    return BadRequest("Discount cannot be set to negative.");

                if(dto.discount_percent > 100)
                    return BadRequest("Discount percent cannot be greater than 100.");



                var percent = dto.discount_percent / 100;
                var discount = new Discounts
                {
                    discount_name = dto.discount_name,
                    discount_amount = dto.discount_amount,
                    discount_percent = percent,
                    discount_status = dto.discount_status,
                    discount_created = DateTime.UtcNow,
                    discount_prefix = dto.discount_prefix
                };
                dbContext.Discounts.Add(discount);
                await dbContext.SaveChangesAsync();

                var audit = new AuditLogs
                {
                    employee_display_id = user,
                    branch_display_id = userBranch,
                    log_action = $"Added a new discount ({dto.discount_name})",
                    log_module = "Discount Management",
                    log_timestamp = DateTime.UtcNow
                };
                dbContext.AuditLogs.Add(audit);
                await dbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                return Ok("Discount added.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, ex.ToString());
            }
        }

        [HttpGet("displayOneDiscount")]
        public async Task<IActionResult> DiscountDetails(int id)
        {
            var displayDiscount = await dbContext.Discounts
                .Where(i => i.discount_id == id)
                .Select(i => new DisplayDiscountDTO
                {
                    discount_id = i.discount_id,
                    discount_name = i.discount_name,
                    discount_amount = i.discount_amount,
                    discount_percent = i.discount_percent,
                    discount_status = i.discount_status,
                    discount_created = i.discount_created,
                    discount_prefix = i.discount_prefix
                })
                .FirstOrDefaultAsync();
            if (displayDiscount == null)
            {
                return NotFound(new { message = "Discount not found" });
            }
            return Ok(displayDiscount);
        }
    }
}
