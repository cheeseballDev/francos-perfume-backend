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
                .FirstOrDefaultAsync(b => b.BatchId == batchId);

                var branch = await dbContext.Branches
                    .FirstOrDefaultAsync(b => b.BranchId == batch.BranchId);

                if(claims.BranchId != branch.BranchId.ToString())
                {
                    return ServiceResult.Fail("You cannot modify another branch's batch");
                }

                if (batch == null)
                {
                    return ServiceResult.Fail("Batch item not found.");
                }

                var batchItems = await dbContext.InventoryBatchItems
                    .FirstOrDefaultAsync(b =>  b.BatchId == batchId && b.ProductId == dto.ProductId);

                if (batchItems == null)
                {
                    return ServiceResult.Fail("Batch item not found.");
                }

                var oldQty = batchItems.Quantity;
                batch.ExpiryDate = dto.ExpiryDate.HasValue ? FilipinoTime.PhDayToUtc(dto.ExpiryDate.Value) : null;
                batchItems.Quantity = dto.Quantity;

                var logMessage = $"Updated batch ({batchId}) for product ({dto.ProductId}) - Reason: {dto.Reason}";

                if (oldQty != dto.Quantity)
                {
                    logMessage += $" - Changed: qty ({oldQty}) to qty ({dto.Quantity})";
                }

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    EmployeeDisplayId = claims.EmployeeDisplayId,
                    EmployeeName = claims.EmployeeName,
                    BranchLocation = claims.BranchLocation,
                    LogAction = logMessage,
                    LogModule = "Inventory Management",
                    LogTimestamp = DateTime.UtcNow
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
        public async Task<ServiceResult> AddInventory(AddInventoryDTO dto, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var branch_id = int.Parse(claims.BranchId);
                var user = claims.EmployeeDisplayId;
                var userBranch = claims.BranchLocation;

                var existingInventory = await dbContext.Inventories
                    .FirstOrDefaultAsync(i =>
                        i.ProductId == dto.product_id &&
                        i.BranchId == branch_id);

                var product = await dbContext.Products
                    .FirstOrDefaultAsync(p => p.ProductId == dto.product_id);

                if (product == null)
                    return ServiceResult.Fail("Product not found.");

                if (product.ProductStatus == null || product.ProductStatus.ToLower() != "active")
                    return ServiceResult.Fail("Product is archived.");

                if (existingInventory != null)
                    return ServiceResult.Fail("Product already exists in Branch inventory.");

                dbContext.Inventories.Add(new Inventory
                {
                    ProductId = dto.product_id,
                    BranchId = branch_id,
                });

                await dbContext.SaveChangesAsync();

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    EmployeeDisplayId = user,
                    EmployeeName = claims.EmployeeName,
                    BranchLocation = userBranch,
                    LogAction = $"Added to inventory ({product.ProductName} - {product.ProductDisplayId})",
                    LogModule = "Inventory Management",
                    LogTimestamp = DateTime.UtcNow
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
        public async Task<ServiceResult> AddInventoryByBarcode(BarcodeScanDTO dto, ClaimsGetter claims)
        {
            if (dto == null || string.IsNullOrWhiteSpace(dto.Barcode))
            {
                return ServiceResult.Fail("Barcode is required.");
            }

            using var transaction =
                await dbContext.Database.BeginTransactionAsync();

            try
            {
                var branchId = int.Parse(claims.BranchId);
                var user = claims.EmployeeDisplayId;
                var userBranch = claims.BranchLocation;

                var product = await dbContext.Products
                    .FirstOrDefaultAsync(p =>
                        p.ProductBarcode == dto.Barcode);

                if (product == null)
                {
                    return ServiceResult.Fail("Product not found with this barcode.");
                }

                if (string.IsNullOrWhiteSpace(product.ProductStatus) || !product.ProductStatus.Equals("active",StringComparison.OrdinalIgnoreCase))
                {
                    return ServiceResult.Fail("Product is archived.");
                }

                var existingInventory = await dbContext.Inventories
                    .FirstOrDefaultAsync(i =>
                        i.ProductId == product.ProductId &&
                        i.BranchId == branchId);

                if (existingInventory != null)
                {
                    return ServiceResult.Fail("Product already exists in Branch inventory.");
                }

                dbContext.Inventories.Add(new Inventory
                {
                    ProductId = product.ProductId,
                    BranchId = branchId
                });

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    EmployeeDisplayId = user,
                    EmployeeName = claims.EmployeeName,
                    BranchLocation = userBranch,
                    LogAction =$"Added to inventory ({product.ProductName} - {product.ProductDisplayId})",
                    LogModule = "Inventory Management",
                    LogTimestamp = DateTime.UtcNow
                });

                await dbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                return ServiceResult.Ok("Inventory updated.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(ex.Message);
            }
        }
    }
}
