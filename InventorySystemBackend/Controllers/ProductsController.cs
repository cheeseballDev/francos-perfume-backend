using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.DTOs.FilterDTOs.InventorySystemBackend.DTOs.FilterDTOs;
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
        private readonly BarcodeLabelService barcodeLabelService;
        private readonly BarcodeListDisplayService barcodeListDisplayService;

        public ProductsController(DatabaseContext dbContext,
            ProductAddingService productAddingService,
            ProductUpdatingService productUpdatingService,
            ProductListDisplayService productListDisplayService,
            BarcodeLabelService barcodeLabelService,
            BarcodeListDisplayService barcodeListDisplayService)
        {
            this.dbContext = dbContext;
            this.productAddingService = productAddingService;
            this.productUpdatingService = productUpdatingService;
            this.productListDisplayService = productListDisplayService;
            this.barcodeLabelService = barcodeLabelService;
            this.barcodeListDisplayService = barcodeListDisplayService;
        }

        [AllowAnonymous]
        [HttpGet("")]
        public async Task<IActionResult> DisplayProducts([FromQuery] ProductFilterDTO filter)
        {
            var result = await productListDisplayService.DisplayProducts(filter);
            return Ok(result.Data);
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> ProductDetails(int id)
        {
            var result = await productListDisplayService.DisplayProductDetails(id);

            if (!result.Success)
                return NotFound(new { message = result.Message });

            return Ok(result.Data);
        }

        [HttpPost("")]
        public async Task<IActionResult> AddProducts(AddProductDTO dto)
        {
            var claims = new ClaimsGetter(User);

            var result = await productAddingService.AddProductAsync(dto, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }

        [HttpPatch("{id:int}")]
        public async Task<IActionResult> UpdateProductDetails(int id, UpdateProductDTO dto)
        {
            var claims = new ClaimsGetter(User);

            var result = await productUpdatingService.UpdateProductAsync(id, dto, claims);

            if (!result.Success)
                return BadRequest(result.Message);

            return Ok(result.Data);
        }


        [AllowAnonymous]
        [HttpGet("filters")]
        public async Task<IActionResult> ProductFilters()
        {
            var result = await productListDisplayService.ProductFilters();
            if (!result.Success)
                return BadRequest(result.Message);
            return Ok(result.Data);
        }

        [AllowAnonymous]
        [HttpGet("barcodes")]
        public async Task<IActionResult> ProductBarcodeDisplay([FromQuery] BarcodeFilterDTO filter)
        {
            var result = await barcodeListDisplayService.DisplayBarcodes(filter);
            if (!result.Success)
                return BadRequest(result.Message);
            return Ok(result.Data);
        }

        [AllowAnonymous]
        [HttpGet("{id:int}/barcode")]
        public async Task<IActionResult> ProductBarcodeDisplayById(int id)
        {
            var result = await barcodeListDisplayService.DisplayBarcodeById(id);
            if (!result.Success)
                return BadRequest(result.Message);
            return Ok(result.Data);
        }

        [AllowAnonymous]
        [HttpGet("{id:int}/barcode/download")]
        public async Task<IActionResult> GenerateBarcodeLabel(int id)
        {
            var claims = new ClaimsGetter(User);

            var product = await dbContext.Products
                .FirstOrDefaultAsync(p => p.ProductId == id);

            if (product == null)
                return NotFound(new { message = "Product not found" });

            if (string.IsNullOrEmpty(product.ProductBarcode))
                return BadRequest(new { message = "Product does not have a barcode assigned" });

            try
            {
                var pdfBytes = await barcodeLabelService.GenerateBarcodePdfAsync(product.ProductBarcode);
                return File(pdfBytes, "application/pdf", $"barcode_{product.ProductName}_{product.ProductBarcode}.pdf");
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Error generating barcode: {ex.Message}" });
            }
        }

        [AllowAnonymous]
        [HttpGet("barcodes/download")]
        public async Task<IActionResult> GenerateAllBarcodeLabels()
        {
            var products = await dbContext.Products
                .Where(p => !string.IsNullOrEmpty(p.ProductBarcode))
                .OrderBy(p => p.ProductName)
                .ToListAsync();

            if (products.Count == 0)
            {
                return NotFound(new
                {
                    message = "No products with barcodes found"
                });
            }

            try
            {
                var pdfBytes = await barcodeLabelService
                    .GenerateBarcodePdfAsync(products);

                return File(
                    pdfBytes,
                    "application/pdf",
                    "all_product_barcodes.pdf");
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    message = $"Error generating barcodes: {ex.Message}"
                });
            }
        }
    }
}
