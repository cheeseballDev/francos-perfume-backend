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

        /*
        [HttpGet("inventory")]
        public async Task<IActionResult> GetInventoryKPI()
        {
            var claims = new ClaimsGetter(User);
            var result = await kpiServices.GetInventoryKPI(claims);

            if (!result.Success)
                return NotFound(new { message = result.Message });
            return Ok(result.Data);
        }
        */
    }
}
