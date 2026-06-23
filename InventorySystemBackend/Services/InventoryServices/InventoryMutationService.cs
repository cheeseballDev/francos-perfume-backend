using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.InventoryDTOs;
using InventorySystemBackend.Models.Entities;
using System.Runtime.CompilerServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;

namespace InventorySystemBackend.Services.InventoryServices
{
    public class InventoryMutationService
    {
        private readonly DatabaseContext dbContext;

        public InventoryMutationService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> UpdateQuantity(int productId, [FromQuery] int inserted_qty, ClaimsGetter claims)
        {
            var exists = await dbContext.Products.AnyAsync(p => p.product_id == productId);
            if (!exists)
                return ServiceResult.Fail("Product not found");

            if (inserted_qty >= 0)
                return ServiceResult.Fail("Quantity must be a negative number for stock deduction");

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
                return ServiceResult.Fail("Insufficient batch stock");

            await dbContext.SaveChangesAsync();

            return ServiceResult.Ok($"Deducted {Math.Abs(inserted_qty)} from {productId}");
        }

        public async Task<ServiceResult> AddInventory(AddInventoryDTO dto, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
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
                    return ServiceResult.Fail("Product not found.");

                if (product.product_status != "active")
                    return ServiceResult.Fail("Product is archived.");

                if (existingInventory != null)
                    return ServiceResult.Fail("Product already exists in branch inventory.");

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

                return ServiceResult.Ok("Inventory updated.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(ex.ToString());
            }
        }
    }
}
