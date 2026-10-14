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
                var role = claims.Role;
                var user = claims.EmployeeDisplayId;
                var userBranch = claims.BranchId;
                var userBranchLocation = claims.BranchLocation;

                var existingBarcodes = await dbContext.Products
                    .Where(p => p.ProductBarcode != null)
                    .Select(p => p.ProductBarcode)
                    .ToListAsync();

                int maxNumber = 0;

                foreach (var barcode in existingBarcodes)
                {
                    if (int.TryParse(barcode, out int number))
                    {
                        if (number > maxNumber)
                        {
                            maxNumber = number;
                        }
                    }
                }

                int nextNumber = maxNumber + 1;

                string barcodeToUse = nextNumber.ToString();

                var products = new Products
                {
                    ProductName = dto.ProductName,
                    ProductType = dto.ProductType,
                    ProductGender = dto.ProductGender,
                    ProductBarcode = barcodeToUse,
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
                    EmployeeName = claims.EmployeeName,
                    BranchLocation = userBranchLocation,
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
