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
        private readonly ForecastInsightService forecastInsightService;

        public ForecastingController(StockForecastingService stockForecastingService, RevenueForecastingService revenueForecastingService, AI_API_StockForecastingService AI_API_ForecastingService, ForecastInsightService forecastInsightService)
        {
            this.stockForecastingService = stockForecastingService;
            this.revenueForecastingService = revenueForecastingService;
            this.AI_API_ForecastingService = AI_API_ForecastingService;
            this.forecastInsightService = forecastInsightService;
        }

        [HttpPost("stocks")]
        public async Task<IActionResult> ForecastStocks([FromBody] StockForecastRequestDTO dto)
        {
            var claims = new ClaimsGetter(User);
            var result = await stockForecastingService.StockForecastAsync(dto, claims);
            if (!result.Success)
                return BadRequest(new { message = result.Message });

            return Ok(result.Data);
        }

        [HttpPost("revenue")]
        public async Task<IActionResult> ForecastRevenue([FromBody] RevenueForecastRequestDTO dto)
        {
            var result = await revenueForecastingService.ForecastRevenueAsync(dto);
            return Ok(result);
        }

        [HttpPost("ai")]
        public async Task<IActionResult> ForecastStocksAI([FromBody] StockForecastRequestDTO dto)
        {
            ClaimsGetter claims = new ClaimsGetter(User);
            var result = await AI_API_ForecastingService.ForecastStockUsingAI(dto, claims);
            if (!result.Success)
                return BadRequest(new { message = result.Message });

            return Ok(result.Data);
        }

        [HttpPost("insights")]
        public async Task<IActionResult> ForecastInsights([FromBody] ForecastInsightRequestDTO dto)
        {
            var claims = new ClaimsGetter(User);
            var result = await forecastInsightService.GetInsightsAsync(dto, claims);
            if (!result.Success)
                return BadRequest(new { message = result.Message });

            return Ok(result.Data);
        }
    }
}
