using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.ArchiveDisplayDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.DisplayAndFilteringServices
{
    public class ArchiveListDisplayService
    {
        private readonly DatabaseContext dbContext;
        public ArchiveListDisplayService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> DisplayArchivedAccounts(ArchiveAccountFilterDTO filter)
        {
            var query = dbContext.ArchivedAccounts.AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                query = query.Where(a =>
                    EF.Functions.ILike(a.AccountArchiveDisplayId, $"%{filter.Search}%") ||
                    EF.Functions.ILike(a.EmployeeDisplayId, $"%{filter.Search}%") ||
                    EF.Functions.ILike(a.Email, $"%{filter.Search}%") ||
                    EF.Functions.ILike(a.FirstName, $"%{filter.Search}%") ||
                    EF.Functions.ILike(a.MiddleName, $"%{filter.Search}%") ||
                    EF.Functions.ILike(a.LastName, $"%{filter.Search}%"));

            }

            if (!string.IsNullOrWhiteSpace(filter.Role))
            {
                query = query.Where(a => a.EmployeeRole == filter.Role);
            }

            if (!string.IsNullOrWhiteSpace(filter.Branch))
            {
                query = query.Where(a => Convert.ToString(a.BranchId) == filter.Branch);
            }

            if (filter.FromDate.HasValue)
            {
                var fromDate = FilipinoTime.StartOfDayUtc(filter.FromDate.Value);

                query = query.Where(i => i.DateArchived >= fromDate);
            }

            if (filter.ToDate.HasValue)
            {
                var toDate = FilipinoTime.EndOfDayUtc(filter.ToDate.Value);

                query = query.Where(i => i.DateArchived <= toDate);
            }

            var totalAccounts = await query.CountAsync();

            var totalAccountsPages = (int)Math.Ceiling(
                totalAccounts / (double)filter.PageSize);

            var data = await query
                .OrderByDescending(a => a.DateArchived)
                .Skip((filter.PageCount - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(a => new DisplayArchivedAccountsDTO
                {
                    AccountArchiveId = a.AccountArchiveId,
                    AccountArchiveDisplayId = a.AccountArchiveDisplayId,
                    EmployeeDisplayId = a.EmployeeDisplayId ?? string.Empty,
                    FirstName = a.FirstName,
                    MiddleName = a.MiddleName,
                    LastName = a.LastName,
                    BranchLocation = a.BranchLocation ?? string.Empty,
                    Email = a.Email ?? string.Empty,
                    EmployeeRole = a.EmployeeRole ?? string.Empty,
                    ArchivedBy = a.ArchivedBy ?? string.Empty,
                    DateArchived = a.DateArchived
                })
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                totalAccounts,
                totalAccountsPages,
                filter.PageCount,
                filter.PageSize,
                data
            });
        }

        public async Task<ServiceResult> DisplayArchivedProducts(ArchiveProductFilterDTO filter)
        {
            var query = dbContext.ArchivedProducts.AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                query = query.Where(a =>
                    EF.Functions.Like(a.ProductArchiveDisplayId, $"%{filter.Search}%") ||
                    EF.Functions.Like(a.ProductDisplayId, $"%{filter.Search}%") ||
                    EF.Functions.Like(a.ProductName, $"%{filter.Search}%"));
            }

            if (!string.IsNullOrWhiteSpace(filter.ProductType))
            {
                query = query.Where(a => a.ProductType == filter.ProductType);
            }

            if (!string.IsNullOrWhiteSpace(filter.ProductGender))
            {
                query = query.Where(a => a.ProductGender == filter.ProductGender);
            }

            if (filter.FromDate.HasValue)
            {
                var fromDate = FilipinoTime.StartOfDayUtc(filter.FromDate.Value);

                query = query.Where(i => i.DateArchived >= fromDate);
            }

            if (filter.ToDate.HasValue)
            {
                var toDate = FilipinoTime.EndOfDayUtc(filter.ToDate.Value);

                query = query.Where(i => i.DateArchived <= toDate);
            }

            var totalProducts = await query.CountAsync();

            var totalProductsPages = (int)Math.Ceiling(
                totalProducts / (double)filter.PageSize);

            var data = await query
                .OrderByDescending(a => a.DateArchived)
                .Skip((filter.PageCount - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(a => new DisplayArchivedProductsDTO
                {
                    ProductArchiveId = a.ProductArchiveId,
                    ProductArchiveDisplayId = a.ProductArchiveDisplayId ?? string.Empty,
                    ProductDisplayId = a.ProductDisplayId ?? string.Empty,
                    ProductName = a.ProductName ?? string.Empty,
                    ProductType = a.ProductType ?? string.Empty,
                    ProductGender = a.ProductGender ?? string.Empty,
                    ProductBarcode = a.ProductBarcode ?? string.Empty,
                    ArchivedBy = a.ArchivedBy ?? string.Empty,
                    DateArchived = a.DateArchived
                })
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                totalProducts,
                totalProductsPages,
                filter.PageCount,
                filter.PageSize,
                data
            });
        }
        public async Task<ServiceResult> DisplayArchiveAccountDetails(int id)
        {
            var archivedAccount = await dbContext.ArchivedAccounts
                .Where(i => i.AccountArchiveId == id)
                .Select(i => new DisplayArchivedAccountsDTO
                {
                    AccountArchiveId = i.AccountArchiveId,
                    AccountArchiveDisplayId = i.AccountArchiveDisplayId,
                    EmployeeDisplayId = i.EmployeeDisplayId ?? string.Empty,
                    FirstName = i.FirstName,
                    MiddleName = i.MiddleName,
                    LastName = i.LastName,
                    Email = i.Email ?? string.Empty,
                    EmployeeRole = i.EmployeeRole ?? string.Empty,
                    ArchivedBy = i.ArchivedBy ?? string.Empty,
                    DateArchived = i.DateArchived
                })
                .FirstOrDefaultAsync();
            if (archivedAccount == null)
            {
                return ServiceResult.Fail("Account not found");
            }
            return ServiceResult.Ok(archivedAccount);
        }
        public async Task<ServiceResult> DisplayArchiveProductDetails(int id)
        {
            var archivedProduct = await dbContext.ArchivedProducts
                .Where(i => i.ProductArchiveId == id)
                .Select(i => new DisplayArchivedProductsDTO
                {
                    ProductArchiveId = i.ProductArchiveId,
                    ProductArchiveDisplayId = i.ProductArchiveDisplayId ?? string.Empty,
                    ProductDisplayId = i.ProductDisplayId ?? string.Empty,
                    ProductName = i.ProductName ?? string.Empty,
                    ProductType = i.ProductType ?? string.Empty,
                    ProductGender = i.ProductGender ?? string.Empty,
                    ProductBarcode = i.ProductBarcode ?? string.Empty,
                    ArchivedBy = i.ArchivedBy ?? string.Empty,
                    DateArchived = i.DateArchived
                })
                .FirstOrDefaultAsync();

            if (archivedProduct == null)
            {
                return ServiceResult.Fail("Product not found");
            }

            return ServiceResult.Ok(archivedProduct);
        }
        public async Task<ServiceResult> ArchiveAccountFilters()
        {
            var employeeRole = await dbContext.ArchivedAccounts
                .Where(p => p.EmployeeRole != null)
                .Select(p => p.EmployeeRole)
                .Distinct()
                .ToListAsync();
            var branches = await dbContext.Branches
                .Select(b => new { b.BranchId, b.BranchDisplayId })
                .ToListAsync();
            return ServiceResult.Ok(new
            {
                EmployeeRoles = employeeRole,
                Branches = branches
            });
        }
        public async Task<ServiceResult> ArchiveProductFilters()
        {
            var productTypes = await dbContext.Products
                .Where(p => p.ProductType != null)
                .Select(p => p.ProductType)
                .Distinct()
                .ToListAsync();
            var productGenders = await dbContext.Products
                .Where(p => p.ProductGender != null)
                .Select(p => p.ProductGender)
                .Distinct()
                .ToListAsync();
            return ServiceResult.Ok(new
            {
                ProductTypes = productTypes,
                ProductGenders = productGenders,
            });
        }
    }
}
