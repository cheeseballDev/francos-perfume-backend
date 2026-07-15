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
                    EF.Functions.Like(a.account_archive_display_id, $"%{filter.Search}%") ||
                    EF.Functions.Like(a.employee_display_id, $"%{filter.Search}%") ||
                    EF.Functions.Like(a.email, $"%{filter.Search}%") ||
                    EF.Functions.Like(a.employee_name, $"%{filter.Search}%"));
            }

            if (!string.IsNullOrWhiteSpace(filter.Role))
            {
                query = query.Where(a => a.employee_role == filter.Role);
            }

            if (!string.IsNullOrWhiteSpace(filter.Branch))
            {
                query = query.Where(a => Convert.ToString(a.branch_id) == filter.Branch);
            }

            if (filter.FromDate.HasValue)
            {
                query = query.Where(a =>
                    a.date_archived >= filter.FromDate.Value);
            }

            if (filter.ToDate.HasValue)
            {
                query = query.Where(a =>
                    a.date_archived <= filter.ToDate.Value);
            }

            var totalAccounts = await query.CountAsync();

            var totalAccountsPages = (int)Math.Ceiling(
                totalAccounts / (double)filter.PageSize);

            var data = await query
                .OrderByDescending(a => a.date_archived)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(a => new DisplayArchivedAccountsDTO
                {
                    AccountArchiveId = a.account_archive_id,
                    AccountArchiveDisplayId = a.account_archive_display_id,
                    EmployeeDisplayId = a.employee_display_id,
                    BranchId = a.branch_id,
                    Email = a.email,
                    EmployeeRole = a.employee_role,
                    ArchivedBy = a.archived_by,
                    DateArchived = a.date_archived
                })
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                totalAccounts,
                totalAccountsPages,
                filter.Page,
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
                    EF.Functions.Like(a.product_archive_display_id, $"%{filter.Search}%") ||
                    EF.Functions.Like(a.product_display_id, $"%{filter.Search}%") ||
                    EF.Functions.Like(a.product_name, $"%{filter.Search}%"));
            }

            if (!string.IsNullOrWhiteSpace(filter.ProductType))
            {
                query = query.Where(a => a.product_type == filter.ProductType);
            }

            if (!string.IsNullOrWhiteSpace(filter.ProductGender))
            {
                query = query.Where(a => a.product_gender == filter.ProductGender);
            }

            if (filter.FromDate.HasValue)
            {
                query = query.Where(a =>
                    a.date_archived >= filter.FromDate.Value);
            }

            if (filter.ToDate.HasValue)
            {
                query = query.Where(a =>
                    a.date_archived <= filter.ToDate.Value);
            }

            var totalAccounts = await query.CountAsync();

            var totalAccountsPages = (int)Math.Ceiling(
                totalAccounts / (double)filter.PageSize);

            var data = await query
                .OrderByDescending(a => a.date_archived)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(a => new DisplayArchivedProductsDTO
                {
                    ProductArchiveId = a.product_archive_id,
                    ProductArchiveDisplayId = a.product_archive_display_id,
                    ProductDisplayId = a.product_display_id,
                    ProductName = a.product_name,
                    ProductType = a.product_type,
                    ProductGender = a.product_gender,
                    ProductBarcode = a.product_barcode,
                    ArchivedBy = a.archived_by,
                    DateArchived = a.date_archived
                })
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                totalAccounts,
                totalAccountsPages,
                filter.Page,
                filter.PageSize,
                data
            });
        }
        public async Task<ServiceResult> DisplayArchiveAccountDetails(int id)
        {
            var archivedAccount = await dbContext.ArchivedAccounts
                .Where(i => i.account_archive_id == id)
                .Select(i => new DisplayArchivedAccountsDTO
                {
                    AccountArchiveId = i.account_archive_id,
                    AccountArchiveDisplayId = i.account_archive_display_id,
                    EmployeeDisplayId = i.employee_display_id,
                    BranchId = i.branch_id,
                    Email = i.email,
                    EmployeeRole = i.employee_role,
                    ArchivedBy = i.archived_by,
                    DateArchived = i.date_archived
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
                .Where(i => i.product_archive_id == id)
                .Select(i => new DisplayArchivedProductsDTO
                {
                    ProductArchiveId = i.product_archive_id,
                    ProductArchiveDisplayId = i.product_archive_display_id,
                    ProductDisplayId = i.product_display_id,
                    ProductName = i.product_name,
                    ProductType = i.product_type,
                    ProductGender = i.product_gender,
                    ProductBarcode = i.product_barcode,
                    ArchivedBy = i.archived_by,
                    DateArchived = i.date_archived
                })
                .FirstOrDefaultAsync();

            if (archivedProduct == null)
            {
                return ServiceResult.Fail("Product not found");
            }

            return ServiceResult.Ok(archivedProduct);
        }
    }
}
