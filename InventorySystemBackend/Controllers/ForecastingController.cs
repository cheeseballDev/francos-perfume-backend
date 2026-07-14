using InventorySystemBackend.Services.ForecastingServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InventorySystemBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ForecastingController : ControllerBase
    {
        private readonly ForecastService forecastService;

        public ForecastingController(ForecastService forecastService)
        {
            this.forecastService = forecastService;
        }

        [AllowAnonymous]
        [HttpGet("sales")]
        public async Task<IActionResult> ForecastSales()
        {
            var result = await forecastService.ForecastSalesAsync();
            return Ok(result);
        }
    }
}
