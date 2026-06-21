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
        private readonly InventoryListDisplayService productListDisplayService;

        public InventoryController(DatabaseContext dbContext, ProductAddingService productAddingService, InventoryListDisplayService productListDisplayService)
        {
            this.dbContext = dbContext;
            this.productAddingService = productAddingService;
            this.productListDisplayService = productListDisplayService;
        }

        [HttpGet("displayAll")]
        public async Task<IActionResult> DisplayInventory([FromQuery] ProductFilterDTO filter)
        {
            var claims = new ClaimsGetter(User);
            var branchId = int.Parse(claims.branchId);
            var role = claims.role;

            var result = await productListDisplayService.DisplayInventory(filter, branchId, role);

            return Ok(result.Data);
        }

        [HttpPost("add")]
        public async Task<IActionResult> AddInventory(AddInventoryDTO dto)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var claims = new ClaimsGetter(User);
                var branch_id = int.Parse(claims.branchId);
                var user = claims.employeeDisplayId;
                var userBranch = claims.branchDisplayId;

                var existingInventory = await dbContext.Inventories
                    .FirstOrDefaultAsync(i =>
                        i.product_id == dto.product_id &&
                        i.branch_id == branch_id);

                var product = await dbContext.Products
                    .FirstOrDefaultAsync(p => p.product_id == dto.product_id);

                if (product == null)
                    return BadRequest("Product not found.");

                if (product.product_status != "active")
                    return BadRequest("Product is arhived.");

                if (existingInventory != null)
                    return BadRequest("Product already exists in branch inventory.");

                dbContext.Inventories.Add(new Inventory
                {
                    product_id = dto.product_id,
                    branch_id = branch_id,
                });

                await dbContext.SaveChangesAsync();

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    employee_display_id = user,
                    branch_display_id = userBranch,
                    log_action = $"Added to inventory ({product.product_display_id})",
                    log_module = "Inventory Management",
                    log_timestamp = DateTime.UtcNow
                });

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return Ok("Inventory updated.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return StatusCode(500, ex.ToString());
            }
        }

        [HttpPatch("updateQuantity/{productId:int}")]
        public async Task<IActionResult> UpdateQuantity(int productId, int inserted_qty)
        {
            if (inserted_qty >= 0)
                return BadRequest("This is for deduction of stock only");

            var deduct = Math.Abs(inserted_qty);

            var batches = await dbContext.InventoryBatchItems
                .Include(b => b.InventoryBatch)
                .Where(b => b.product_id == productId)
                .OrderBy(b => b.created_at)
                .ToListAsync();

            foreach (var batch in batches)
            {
                if (deduct <= 0)
                    break;

                if (batch.quantity <= 0)
                    continue;

                if (batch.quantity >= deduct)
                {
                    batch.quantity -= deduct;
                    deduct = 0;
                }
                else
                {
                    deduct -= batch.quantity;
                    batch.quantity = 0;
                }
            }

            if (deduct > 0)
                return BadRequest("Insufficient batch stock");

            await dbContext.SaveChangesAsync();

            return Ok(new
            {
                message = $"Deducted {Math.Abs(inserted_qty)} from {productId}"
            });
        }

        [HttpPut("displayOneInventory/{id:int}")]
        public async Task<IActionResult> InventoryDetails(int id)
        {
            var claims = new ClaimsGetter(User);
            var branchId = int.Parse(claims.branchId);
            var role = claims.role;

            var query = dbContext.Inventories
                .Include(i => i.Branch)
                .Include(i => i.Products)
                .Where(i => i.product_id == id);

            if (role != "OWNER")
            {
                query = query.Where(i => i.branch_id == branchId);
            }

            var displayInventory = await query.Select(i => new DisplayInventoryDTO
            {
                product_id = i.product_id,
                branch_display_id = i.Branch.branch_display_id,
                branch_name = i.Branch.branch_location,
                product_qty = dbContext.InventoryBatchItems
                    .Where(b => b.product_id == i.product_id && b.InventoryBatch.branch_id == i.branch_id)
                    .Sum(b => (int?)b.quantity) ?? 0,
                product_display_id = i.Products.product_display_id,
                product_name = i.Products.product_name,
                product_type = i.Products.product_type,
                product_gender = i.Products.product_gender,
                product_barcode = i.Products.product_barcode,
                product_status = i.Products.product_status,
                product_price = i.Products.product_price,
                product_image_url = i.Products.product_image_url,
                product_date_created = i.Products.product_date_created
            }).FirstOrDefaultAsync();

            if (displayInventory == null)
                return NotFound(new { message = "Inventory not found" });

            return Ok(displayInventory);
        }

        [HttpGet("productBatches/{productId:int}")]
        public async Task<IActionResult> GetProductBatches(int productId)
        {
            var claims = new ClaimsGetter(User);
            var branchId = int.Parse(claims.branchId);
            var role = claims.role;

            var batchQuery = dbContext.InventoryBatchItems
                .Include(b => b.InventoryBatch)
                .Where(b => b.product_id == productId);

            if (role != "OWNER")
            {
                batchQuery = batchQuery.Where(b => b.InventoryBatch.branch_id == branchId);
            }

            var batches = await batchQuery
                .OrderByDescending(b => b.created_at)
                .Select(b => new
                {
                    b.batch_id,
                    b.batch_item_id,
                    b.product_id,
                    b.Product.product_name,
                    b.InventoryBatch.branch_id,
                    b.InventoryBatch.Branch.branch_location,
                    b.quantity,
                    b.created_at
                })
                .ToListAsync();

            var batch_total = batches.Sum(b => b.quantity);

            var inventory_total = await dbContext.InventoryBatchItems
                .Where(b => b.product_id == productId &&
                            (role == "OWNER" || b.InventoryBatch.branch_id == branchId))
                .SumAsync(b => (int?)b.quantity) ?? 0;

            return Ok(new
            {
                product_id = productId,
                inventory_total,
                batch_total,
                batches
            });
        }
    }
}