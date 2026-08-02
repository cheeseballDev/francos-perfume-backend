using InventorySystemBackend.Services.ForecastingServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using InventorySystemBackend.DTOs.ForecastingDTOs;
using InventorySystemBackend.Services;

namespace InventorySystemBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ForecastingController : ControllerBase
    {
        private readonly StockForecastingService stockForecastingService;
        private readonly RevenueForecastingService revenueForecastingService;

        public ForecastingController(StockForecastingService stockForecastingService, RevenueForecastingService revenueForecastingService)
        {
            this.stockForecastingService = stockForecastingService;
            this.revenueForecastingService = revenueForecastingService;
        }

        [AllowAnonymous]
        [HttpPost("stocks")]
        public async Task<IActionResult> ForecastStocks([FromBody] StockForecastRequestDTO dto)
        {
            var claims = new ClaimsGetter(User);
            var result = await stockForecastingService.StockForecastAsync(dto, claims);
            return Ok(result);
        }

        [AllowAnonymous]
        [HttpPost("revenue")]
        public async Task<IActionResult> ForecastRevenue([FromBody] RevenueForecastRequestDTO dto)
        {
            var result = await revenueForecastingService.ForecastRevenueAsync(dto);
            return Ok(result);
        }
    }
}
