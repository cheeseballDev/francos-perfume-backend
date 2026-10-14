using InventorySystemBackend.Data;
using InventorySystemBackend.Services;
using Microsoft.AspNetCore.Mvc;

namespace InventorySystemBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class KPIController : ControllerBase
    {
        private readonly DatabaseContext dbContext;
        private readonly KPISerivces kpiServices;

        public KPIController(DatabaseContext dbContext, KPISerivces kpiServices)
        {
            this.dbContext = dbContext;
            this.kpiServices = kpiServices;
        }

        [HttpGet("inventory/low_stock")]
        public async Task<IActionResult> GetLowStockKPI()
        {
            var claims = new ClaimsGetter(User);
            var result = await kpiServices.GetLowStockKPI(claims);

            if (!result.Success)
                return NotFound(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpGet("requests")]
        public async Task<IActionResult> GetRequestsInUserStageKPI()
        {
            var claims = new ClaimsGetter(User);
            var result = await kpiServices.GetRequestsInUserStageKPI(claims);

            if (!result.Success)
                return NotFound(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpGet("deliveries")]
        public async Task<IActionResult> GetUpcomingDeliveriesKPI()
        {
            var claims = new ClaimsGetter(User);
            var result = await kpiServices.GetUpcomingDeliveriesKPI(claims);

            if (!result.Success)
                return NotFound(new { message = result.Message });
            return Ok(result.Data);
        }
    }
}
