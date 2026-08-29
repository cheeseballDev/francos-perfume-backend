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
        private readonly AI_API_StockForecastingService AI_API_ForecastingService;

        public ForecastingController(StockForecastingService stockForecastingService, RevenueForecastingService revenueForecastingService, AI_API_StockForecastingService AI_API_ForecastingService)
        {
            this.stockForecastingService = stockForecastingService;
            this.revenueForecastingService = revenueForecastingService;
            this.AI_API_ForecastingService = AI_API_ForecastingService;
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

        [AllowAnonymous]
        [HttpPost("stocksAI")]
        public async Task<IActionResult> ForecastStocksAI([FromBody] StockForecastRequestDTO dto)
        {
            ClaimsGetter claims = new ClaimsGetter(User);
            var result = await AI_API_ForecastingService.ForecastStockUsingAI(dto, claims);
            return Ok(result);
        }
    }
}
