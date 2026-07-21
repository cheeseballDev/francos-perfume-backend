using InventorySystemBackend.Services.ForecastingServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using InventorySystemBackend.DTOs.ForecastingDTOs;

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
        [HttpGet("stocks")]
        public async Task<IActionResult> ForecastStocks()
        {
            var result = await stockForecastingService.ForecastStocksAsync();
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
