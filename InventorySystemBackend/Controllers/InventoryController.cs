using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.DTOs.InventoryDTOs;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
using InventorySystemBackend.Services.InventoryServices;
using InventorySystemBackend.Services.ProductServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace InventorySystemBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class InventoryController : ControllerBase
    {
        private readonly DatabaseContext dbContext;
        private readonly ProductAddingService productAddingService;
        private readonly InventoryListDisplayService inventoryListDisplayService;
        private readonly InventoryMutationService inventoryMutationService;
        private readonly InventoryBatchService inventoryBatchService;

        public InventoryController(DatabaseContext dbContext, ProductAddingService productAddingService, InventoryListDisplayService inventoryListDisplayService, InventoryMutationService inventoryMutationService, InventoryBatchService inventoryBatchService)
        {
            this.dbContext = dbContext;
            this.productAddingService = productAddingService;
            this.inventoryListDisplayService = inventoryListDisplayService;
            this.inventoryMutationService = inventoryMutationService;
            this.inventoryBatchService = inventoryBatchService;
        }

        [HttpGet("")]
        public async Task<IActionResult> GetAllInventory([FromQuery] ProductFilterDTO filter, CancellationToken cancellationToken)
        {
            var claims = new ClaimsGetter(User);
            var result = await inventoryListDisplayService.DisplayAllInventory(filter, claims, cancellationToken);

            if (!result.Success)
                return Ok(new { TotalInventories = 0, TotalInventoriesPages = 0, filter.PageCount, filter.PageSize, data = new List<object>() });
            return Ok(result.Data);
        }

        // can be used for item details? but then what is product information for?
        [HttpGet("{productId:int}")]
        public async Task<IActionResult> GetInventoryItemDetails(int productId)
        {
            var claims = new ClaimsGetter(User);
            var result = await inventoryListDisplayService.DisplayInventoryItemDetails(productId, claims);
            
            if(!result.Success)
                return NotFound(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpGet("batch")]
        public async Task<IActionResult> GetInventoryBatches([FromQuery] DisplayInventoryBatchDTO dto)
        {
            var claims = new ClaimsGetter(User);
            var result = await inventoryBatchService.DisplayInventoryBatches(dto, claims);

            if (!result.Success)
                return Ok(new { dto.ProductId, InventoryTotal = 0, BatchTotal = 0, Batches = new List<object>() });
            return Ok(result.Data);
        }


        [HttpPatch("batch/{batchId:int}")]
        public async Task<IActionResult> UpdateInventoryBatch(int batchId, [FromBody] EditBatchDTO dto)
        {
            var claims = new ClaimsGetter(User);
            var result = await inventoryMutationService.UpdateBatch(batchId, dto, claims);

            if (!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(new { message = result.Message });
        }


        [HttpPost("")]
        public async Task<IActionResult> AddNewInventory(AddInventoryDTO dto)
        {
            var claims = new ClaimsGetter(User);
            var result = await inventoryMutationService.AddInventory(dto, claims);

            if (!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(new { message = result.Message } );
        }

        [AllowAnonymous]
        [HttpGet("filters")]
        public async Task<IActionResult> GetInventoryFilters()
        {
            var result = await inventoryListDisplayService.InventoryFilters();
            if (!result.Success)
                return NotFound(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpPost("scan")]
        public async Task<IActionResult> AddNewInventoryBarcode([FromBody] BarcodeScanDTO dto)
        {
            var claims = new ClaimsGetter(User);
            var result = await inventoryMutationService.AddInventoryByBarcode(dto, claims);
            if (!result.Success)
                return BadRequest(result.Message);
            return Ok(result.Data);
        }

        [HttpGet("{branchId:int}/slow-moving")]
        public async Task<IActionResult> GetSlowMovingProducts(int branchId, CancellationToken cancellationToken)
        {
            var result = await inventoryListDisplayService.SlowMovingInventoryList(branchId);
            if (!result.Success)
                return BadRequest(result.Message);
            return Ok(result.Data);
        }
    }
}