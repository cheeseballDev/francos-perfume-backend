using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.DTOs.ProductDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using InventorySystemBackend.Services.DisplayAndFilteringServices;
using InventorySystemBackend.Services.EmployeeServices;
using InventorySystemBackend.Services.ProductServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using static System.Net.WebRequestMethods;

namespace InventorySystemBackend.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly DatabaseContext dbContext;
        private readonly ProductAddingService productAddingService;
        private readonly ProductUpdatingService productUpdatingService;
        private readonly ProductListDisplayService productListDisplayService;

        public ProductsController(DatabaseContext dbContext, 
            ProductAddingService productAddingService, 
            ProductUpdatingService productUpdatingService,
            ProductListDisplayService productListDisplayService)
        {
            this.dbContext = dbContext;
            this.productAddingService = productAddingService;
            this.productUpdatingService = productUpdatingService;
            this.productListDisplayService = productListDisplayService;
        }

        [HttpGet("displayAll")]
        public async Task<IActionResult> DisplayProducts([FromQuery] ProductFilterDTO filter)
        {
            var claims = new ClaimsGetter(User);
            var branchId = int.Parse(claims.BranchId);
            var role = claims.Role;

            var result = await productListDisplayService.DisplayProducts(filter);

            return Ok(result.Data);
        }

        [HttpPost("add")]
        public async Task<IActionResult> AddProducts(AddProductDTO dto)
        {
            var claims = new ClaimsGetter(User);

            var result = await productAddingService.AddProductAsync(dto, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpPut("updateProduct/{id:int}")]
        public async Task<IActionResult> UpdateProductInformation(int id, UpdateProductDTO dto)
        {
            var claims = new ClaimsGetter(User);

            var result = await productUpdatingService.UpdateProductAsync(id, dto, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpGet("displayOneProduct/{id:int}")]
        public async Task<IActionResult> ProductDetails(int id)
        {
            var result = await productListDisplayService.DisplayProductDetails(id);

            if (!result.Success)
                return NotFound(new { message = result.Message });

            return Ok(result.Data);
        }

        [AllowAnonymous]
        [HttpGet("productFilters")]
        public async Task<IActionResult> ProductFilters()
        {
            var result = await productListDisplayService.ProductFilters();
            if (!result.Success)
                return BadRequest(result.Message);
            return Ok(result.Data);
        }
    }
}
