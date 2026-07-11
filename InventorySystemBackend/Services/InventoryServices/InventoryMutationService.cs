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

        public async Task<ServiceResult> UpdateBatch(int batchId, EditBatchDTO dto, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var batch = await dbContext.InventoryBatch
                .FirstOrDefaultAsync(b => b.batch_id == batchId);

                if (batch == null)
                {
                    return ServiceResult.Fail("Batch item not found.");
                }

                var batchItems = await dbContext.InventoryBatchItems
                    .FirstOrDefaultAsync(b =>
                        b.batch_id == batchId
                        &&
                        b.product_id == dto.product_id);

                if (batchItems == null)
                {
                    return ServiceResult.Fail("Batch item not found.");
                }


                batch.expiry_date = dto.expiry_date;
                batchItems.quantity = dto.quantity;

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    employee_display_id = claims.employeeDisplayId,
                    branch_display_id = claims.branchDisplayId,
                    log_action = $"Updated batch ({batchId} for product ({dto.product_id}) - Reason: {dto.reason}",
                    log_module = "Inventory Management",
                    log_timestamp = DateTime.UtcNow
                });

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return ServiceResult.Ok("Batch updated.");

            } catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(ex.ToString());
            }
        }
        // CURRENTLY NOT USED
        /*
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
        */
    }
}
