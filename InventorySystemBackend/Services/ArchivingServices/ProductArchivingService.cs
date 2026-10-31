using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
namespace InventorySystemBackend.Services.ArchivingServices
{
    public class ProductArchivingService        
    {
        private readonly DatabaseContext dbContext;
        public ProductArchivingService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> ArchiveProduct(int id, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var employeeId = Convert.ToInt32(claims.EmployeeId);
                var profile = dbContext.EmployeeProfiles
                    .Include(x => x.Branch)
                    .FirstOrDefault(x => x.EmployeeId == employeeId);

                var product = await dbContext.Products
                    .FirstOrDefaultAsync(x => x.ProductId == id);

                var productQty = await dbContext.InventoryBatchItems
                    .Where(x => x.ProductId == id)
                    .SumAsync(x => (int?)x.Quantity) ?? 0;

                if (product == null)
                    return ServiceResult.Fail("Product not found");

                if (product.ProductStatus == "ARCHIVED")
                    return ServiceResult.Fail("Product is already archived");

                if(productQty > 0)
                    return ServiceResult.Fail("Product cannot be archived because it has remaining stock");

                var archive = new ArchivedProducts
                {
                    ProductId = product.ProductId,
                    ProductDisplayId = product.ProductDisplayId,
                    ProductName = product.ProductName,
                    ProductType = product.ProductType,
                    ProductGender = product.ProductGender,
                    ProductBarcode = product.ProductBarcode,
                    ArchivedBy = $"{profile.FirstName} {profile.LastName}" ?? "Jeffrey Epstein",
                    DateArchived = DateTime.UtcNow
                };
                dbContext.ArchivedProducts.Add(archive);

                product.ProductStatus = "ARCHIVED";

                var audit = new AuditLogs
                {
                    EmployeeDisplayId = profile.EmployeeDisplayId,
                    EmployeeName = claims.EmployeeName,
                    BranchLocation = profile.Branch.BranchLocation,
                    LogAction = $"Archived product ({product.ProductDisplayId})",
                    LogModule = "Product Management",
                    LogTimestamp = DateTime.UtcNow
                };
                dbContext.AuditLogs.Add(audit);

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return ServiceResult.Ok(new
                {
                    archive.ProductArchiveId,
                    archive.ProductArchiveDisplayId,
                    product.ProductId,
                    product.ProductStatus
                });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(ex.ToString());
            }
        }
        public async Task<ServiceResult> RestoreProduct(int id, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var employeeId = Convert.ToInt32(claims.EmployeeId);
                var profile = dbContext.EmployeeProfiles
                    .Include(x => x.Branch)
                    .FirstOrDefault(x => x.EmployeeId == employeeId);
                var archivedProduct = await dbContext.ArchivedProducts
                    .FirstOrDefaultAsync(x => x.ProductArchiveId == id);
                var product = await dbContext.Products
                    .FirstOrDefaultAsync(x => x.ProductId == archivedProduct.ProductId);
                if (product == null)
                    return ServiceResult.Fail("Product not found");
                if (product.ProductStatus != "ARCHIVED")
                    return ServiceResult.Fail("Product is not archived");
                product.ProductStatus = "ACTIVE";

                if (archivedProduct == null)
                    return ServiceResult.Fail("Archived product record not found");

                var audit = new AuditLogs
                {
                    EmployeeDisplayId = profile.EmployeeDisplayId,
                    EmployeeName = claims.EmployeeName,
                    BranchLocation = profile.Branch.BranchLocation,
                    LogAction = $"Restored product ({product.ProductDisplayId})",
                    LogModule = "Product Management",
                    LogTimestamp = DateTime.UtcNow
                };
                dbContext.ArchivedProducts.Remove(archivedProduct);
                dbContext.AuditLogs.Add(audit);
                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();
                return ServiceResult.Ok(new
                {
                    product.ProductId,
                    product.ProductStatus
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