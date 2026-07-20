using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.ProductDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
namespace InventorySystemBackend.Services.ProductServices
{
    public class ProductUpdatingService
    {
        private readonly DatabaseContext dbContext;

        public ProductUpdatingService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> UpdateProductAsync(int id, UpdateProductDTO dto, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var role = claims.Role;
                var user = claims.EmployeeDisplayId;
                var userBranch = claims.BranchDisplayId;
                var products = await dbContext.Products.FindAsync(id);

                if (products == null)
                    return ServiceResult.Fail("Product not found");

                products.ProductName = dto.ProductName;
                products.ProductType = dto.ProductType;
                products.ProductGender = dto.ProductGender;
                products.ProductBarcode = dto.ProductBarcode;
                products.ProductDescription = dto.ProductDescription;
                products.ProductPrice = dto.ProductPrice;
                products.ProductImageUrl = dto.ProductImageUrl;

                await dbContext.SaveChangesAsync();

                var audit = new AuditLogs
                {
                    EmployeeDisplayId = user,
                    BranchDisplayId = userBranch,
                    LogAction = $"Updated product ({products.ProductDisplayId})",
                    LogModule = "Product Management",
                    LogTimestamp = DateTime.UtcNow
                };
                dbContext.AuditLogs.Add(audit);
                await dbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                return ServiceResult.Ok(new
                {
                    products.ProductDisplayId,
                    products.ProductName,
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
