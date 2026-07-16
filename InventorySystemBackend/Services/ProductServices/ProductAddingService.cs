using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.ProductDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
namespace InventorySystemBackend.Services.ProductServices
{
    public class ProductAddingService
    {
        private readonly DatabaseContext dbContext;

        public ProductAddingService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> AddProductAsync(AddProductDTO dto, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var role = claims.role;
                var user = claims.employeeDisplayId;
                var userBranch = claims.branchId;
                var userBranchDisplayId = claims.branchDisplayId;

                var products = new Products
                {
                    ProductName = dto.ProductName,
                    ProductType = dto.ProductType,
                    ProductGender = dto.ProductGender,
                    ProductBarcode = dto.ProductBarcode,
                    ProductDateCreated = DateTime.UtcNow,
                    ProductStatus = "active",
                    ProductDescription = dto.ProductDescription,
                    ProductPrice = dto.ProductPrice,
                    ProductImageUrl = dto.ProductImageUrl
                };

                dbContext.Products.Add(products);
                await dbContext.SaveChangesAsync();

                //pending for removal
                var addInventory = new Inventory
                {
                    ProductId = products.ProductId,
                    BranchId = int.Parse(userBranch),
                };
               
                dbContext.Inventories.Add(addInventory);
                await dbContext.SaveChangesAsync();

                var audit = new AuditLogs
                {
                    EmployeeDisplayId = user,
                    BranchDisplayId = userBranchDisplayId,
                    LogAction = $"Added product ({products.ProductDisplayId})",
                    LogModule = "Product Management",
                    LogTimestamp = DateTime.UtcNow
                };
                dbContext.AuditLogs.Add(audit);
                await dbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                return ServiceResult.Ok(new
                {
                    products.ProductId,
                    products.ProductDisplayId
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(ex.ToString());
            }
        }
    }
}
