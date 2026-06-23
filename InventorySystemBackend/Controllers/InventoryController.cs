using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs;
using InventorySystemBackend.DTOs.ArchiveDisplayDTOs;
using InventorySystemBackend.DTOs.DeliveryDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.DTOs.InventoryDTOs;
using InventorySystemBackend.DTOs.ProductDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
using InventorySystemBackend.Services.InventoryServices;
using InventorySystemBackend.Services.ProductServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections;
using System.Data;
using System.Text.RegularExpressions;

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


        [HttpGet("displayAllInventory")]
        public async Task<IActionResult> DisplayAllInventory([FromQuery] ProductFilterDTO filter)
        {
            var claims = new ClaimsGetter(User);
            var result = await inventoryListDisplayService.DisplayAllInventory(filter, claims);

            if(!result.Success)
               return NotFound(new { message = result.Message });
            return Ok(result.Data);
        }


        [HttpPost("addInventory")]
        public async Task<IActionResult> AddInventory(AddInventoryDTO dto)
        {
            var claims = new ClaimsGetter(User);
            var result = await inventoryMutationService.AddInventory(dto, claims);

            if(!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(result.Message);
        }

        [HttpPatch("updateQuantity/{productId:int}")]
        public async Task<IActionResult> UpdateQuantity(int productId, int inserted_qty)
        {
            var claims = new ClaimsGetter(User);
            var result = await inventoryMutationService.UpdateQuantity(productId, inserted_qty, claims);

            if(!result.Success)
                return BadRequest(new { message = result.Message });
            return Ok(new { message = result.Message });
        }

        [HttpGet("displayInventoryItemDetails/{id:int}")]
        public async Task<IActionResult> DisplayInventoryItemDetails(int id)
        {
            var claims = new ClaimsGetter(User);
            var result = await inventoryListDisplayService.DisplayInventoryItemDetails(id, claims);
            
            if(!result.Success)
                return NotFound(new { message = result.Message });
            return Ok(result.Data);
        }

        [HttpGet("displayInventoryBatches/{productId:int}")]
        public async Task<IActionResult> DisplayInventoryBatches(int productId)
        {
            var claims = new ClaimsGetter(User);
            var result = await inventoryBatchService.DisplayInventoryBatches(productId, claims);

            if(!result.Success)
                return NotFound(new { message = result.Message });

            return Ok(result.Data);
        }
    }
}