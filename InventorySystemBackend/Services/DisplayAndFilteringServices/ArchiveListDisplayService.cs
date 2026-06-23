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

            if (!string.IsNullOrWhiteSpace(filter.search))
            {
                query = query.Where(a =>
                    EF.Functions.Like(a.account_archive_display_id, $"%{filter.search}%") ||
                    EF.Functions.Like(a.employee_display_id, $"%{filter.search}%") ||
                    EF.Functions.Like(a.email, $"%{filter.search}%") ||
                    EF.Functions.Like(a.employee_name, $"%{filter.search}%"));
            }

            if (!string.IsNullOrWhiteSpace(filter.role))
            {
                query = query.Where(a => a.employee_role == filter.role);
            }

            if (!string.IsNullOrWhiteSpace(filter.branch))
            {
                query = query.Where(a => Convert.ToString(a.branch_id) == filter.branch);
            }

            if (filter.fromDate.HasValue)
            {
                query = query.Where(a =>
                    a.date_archived >= filter.fromDate.Value);
            }

            if (filter.toDate.HasValue)
            {
                query = query.Where(a =>
                    a.date_archived <= filter.toDate.Value);
            }

            var totalAccounts = await query.CountAsync();

            var totalAccountsPages = (int)Math.Ceiling(
                totalAccounts / (double)filter.pageSize);

            var data = await query
                .OrderByDescending(a => a.date_archived)
                .Skip((filter.page - 1) * filter.pageSize)
                .Take(filter.pageSize)
                .Select(a => new DisplayArchivedAccountsDTO
                {
                    account_archive_id = a.account_archive_id,
                    account_archive_display_id = a.account_archive_display_id,
                    employee_display_id = a.employee_display_id,
                    branch_id = a.branch_id,
                    email = a.email,
                    role = a.employee_role,
                    archived_by = a.archived_by,
                    date_archived = a.date_archived
                })
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                totalAccounts,
                totalAccountsPages,
                filter.page,
                filter.pageSize,
                data
            });
        }

        public async Task<ServiceResult> DisplayArchivedProducts(ArchiveProductFilterDTO filter)
        {
            var query = dbContext.ArchivedProducts.AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.search))
            {
                query = query.Where(a =>
                    EF.Functions.Like(a.product_archive_display_id, $"%{filter.search}%") ||
                    EF.Functions.Like(a.product_display_id, $"%{filter.search}%") ||
                    EF.Functions.Like(a.product_name, $"%{filter.search}%"));
            }

            if (!string.IsNullOrWhiteSpace(filter.product_type))
            {
                query = query.Where(a => a.product_type == filter.product_type);
            }

            if (!string.IsNullOrWhiteSpace(filter.product_gender))
            {
                query = query.Where(a => a.product_gender == filter.product_gender);
            }


            if (filter.fromDate.HasValue)
            {
                query = query.Where(a =>
                    a.date_archived >= filter.fromDate.Value);
            }

            if (filter.toDate.HasValue)
            {
                query = query.Where(a =>
                    a.date_archived <= filter.toDate.Value);
            }

            var totalAccounts = await query.CountAsync();

            var totalAccountsPages = (int)Math.Ceiling(
                totalAccounts / (double)filter.pageSize);

            var data = await query
                .OrderByDescending(a => a.date_archived)
                .Skip((filter.page - 1) * filter.pageSize)
                .Take(filter.pageSize)
                .Select(a => new DisplayArchivedProductsDTO
                {
                    product_archive_id = a.product_archive_id,
                    product_archive_display_id = a.product_archive_display_id,
                    product_display_id = a.product_display_id,
                    product_name = a.product_name,
                    product_type = a.product_type,
                    product_gender = a.product_gender,
                    product_barcode = a.product_barcode,
                    archived_by = a.archived_by,
                    date_archived = a.date_archived
                })
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                totalAccounts,
                totalAccountsPages,
                filter.page,
                filter.pageSize,
                data
            });
        }
        public async Task<ServiceResult> DisplayArchiveAccountDetails(int id)
        {
            var archivedAccount = await dbContext.ArchivedAccounts
                .Where(i => i.account_archive_id == id)
                .Select(i => new DisplayArchivedAccountsDTO
                {
                    account_archive_id = i.account_archive_id,
                    account_archive_display_id = i.account_archive_display_id,
                    employee_display_id = i.employee_display_id,
                    branch_id = i.branch_id,
                    email = i.email,
                    role = i.employee_role,
                    archived_by = i.archived_by,
                    date_archived = i.date_archived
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
                    product_archive_id = i.product_archive_id,
                    product_archive_display_id = i.product_archive_display_id,
                    product_display_id = i.product_display_id,
                    product_name = i.product_name,
                    product_type = i.product_type,
                    product_gender = i.product_gender,
                    product_barcode = i.product_barcode,
                    archived_by = i.archived_by,
                    date_archived = i.date_archived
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
