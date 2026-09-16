using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.POSDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
using InventorySystemBackend.Models.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using InventorySystemBackend.Services.ProductServices;
using InventorySystemBackend.DTOs.InventoryDTOs;

namespace InventorySystemBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class POSController : ControllerBase
    {
        private readonly POSService posService;
        private readonly DatabaseContext dbContext;
        private readonly POSProductListDisplayService POSProductListDisplayService;
        private readonly BarcodeLabelService barcodeLabelService;

        public POSController(POSService posService, DatabaseContext dbContext, POSProductListDisplayService POSProductListDisplayService, BarcodeLabelService barcodeLabelService)
        {
            this.posService = posService;
            this.dbContext = dbContext;
            this.POSProductListDisplayService = POSProductListDisplayService;
            this.barcodeLabelService = barcodeLabelService;
        }

        [HttpPost("checkout")]
        public async Task<IActionResult> Checkout(POSDTO posdto)
        {
            var claims = new ClaimsGetter(User);

            var result = await posService.CheckoutAsync(posdto, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpGet("displayProductsPOS")]
        public async Task<IActionResult> DisplayProductsPOS([FromQuery] ProductFilterDTO filter)
        {
            var claims = new ClaimsGetter(User);
            var result = await POSProductListDisplayService.DisplayProductsPOS(filter, claims);
            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [AllowAnonymous]
        [HttpGet("POSFilters")]
        public async Task<IActionResult> POSFilters()
        {
            var result = await POSProductListDisplayService.POSFilters();
            if (!result.Success)
                return BadRequest(result.Message);
            return Ok(result.Data);
        }

        [HttpPost("scan")]
        public async Task<IActionResult> ScanBarcode([FromBody] BarcodeScanDTO dto)
        {
            var claims = new ClaimsGetter(User);
            var result = await posService.ScanBarcodeAsync(dto, claims);
            if (!result.Success)
                return BadRequest(result.Message);
            return Ok(result.Data);
        }
    }
}