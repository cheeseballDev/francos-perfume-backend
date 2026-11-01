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
        private readonly KPIServices kpiServices;

        public KPIController(DatabaseContext dbContext, KPIServices kpiServices)
        {
            this.dbContext = dbContext;
            this.kpiServices = kpiServices;
        }

        [HttpGet("inventory/low-stock")]
        public async Task<IActionResult> GetLowStockKPI()
        {
            var claims = new ClaimsGetter(User);
            var result = await kpiServices.GetLowStockKPI(claims);

            if (!result.Success)
                return NotFound(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpGet("request/pending")]
        public async Task<IActionResult> GetRequestsInUserStageKPI()
        {
            var claims = new ClaimsGetter(User);
            var result = await kpiServices.GetRequestsInUserStageKPI(claims);

            if (!result.Success)
                return NotFound(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpGet("delivery/upcoming")]
        public async Task<IActionResult> GetUpcomingDeliveriesKPI()
        {
            var claims = new ClaimsGetter(User);
            var result = await kpiServices.GetUpcomingDeliveriesKPI(claims);

            if (!result.Success)
                return NotFound(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpGet("request/pending/approval")]
        public async Task<IActionResult> GetPendingApprovalsKPI()
        {
            var claims = new ClaimsGetter(User);
            var result = await kpiServices.GetPendingApprovalsKPI(claims);

            if (!result.Success)
                return NotFound(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpGet("revenue/total")]
        public async Task<IActionResult> GetTotalRevenueKPI([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate)
        {
            var claims = new ClaimsGetter(User);
            var result = await kpiServices.GetTotalRevenueKPI(claims, fromDate, toDate);

            if (!result.Success)
                return NotFound(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpGet("transaction/recent")]
        public async Task<IActionResult> GetRecentTransactionsKPI([FromQuery] DateTime? fromDate, [FromQuery] DateTime? toDate)
        {
            var claims = new ClaimsGetter(User);
            var result = await kpiServices.GetRecentTransactionsKPI(claims, fromDate, toDate);

            if (!result.Success)
                return NotFound(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpGet("inventory/stock-count")]
        public async Task<IActionResult> GetInventoryStockCountKPI()
        {
            var claims = new ClaimsGetter(User);
            var result = await kpiServices.GetInventoryStockCountKPI(claims);
            if (!result.Success)
                return NotFound(new { message = result.Message });
            return Ok(result.Data);
        }
    }
}
