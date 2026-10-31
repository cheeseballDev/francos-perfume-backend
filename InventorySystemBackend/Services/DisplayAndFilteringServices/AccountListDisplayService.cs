using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.EmployeeDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace InventorySystemBackend.Services.DisplayAndFilteringServices
{
    public class AccountListDisplayService
    {
        private readonly DatabaseContext dbContext;

        public AccountListDisplayService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> DisplayAccounts(AccountFilterDTO filter, ClaimsGetter claims)
        {
            var query = dbContext.EmployeeProfiles
                .Include(e => e.EmployeeAuths)
                .Include(e => e.Branch)
                .Where(e => e.EmployeeAuths.AccountStatus.ToUpper() != "ARCHIVED")
                .AsQueryable();

            if (claims.Role != "OWNER" && claims.Role != "ADMIN")
            {
                query = query.Where(i => i.BranchId == Convert.ToInt32(claims.BranchId));
            }

            if (!string.IsNullOrEmpty(filter.Search))
            {
                query = query.Where(i =>
                    EF.Functions.ILike(i.FirstName, $"%{filter.Search}%") || 
                    EF.Functions.ILike(i.MiddleName, $"%{filter.Search}%") ||
                    EF.Functions.ILike(i.LastName, $"%{filter.Search}%") ||
                    EF.Functions.ILike(i.EmployeeAuths.Email, $"%{filter.Search}%") ||
                    EF.Functions.ILike(i.EmployeeDisplayId, $"%{filter.Search}%"));
            }

            if (filter.FromDate.HasValue)
            {
                var fromDate = FilipinoTime.StartOfDayUtc(filter.FromDate.Value);

                query = query.Where(i => i.EmployeeAuths.CreatedAt >= fromDate);
            }

            if (filter.ToDate.HasValue)
            {
                var toDate = FilipinoTime.EndOfDayUtc(filter.ToDate.Value);

                query = query.Where(i => i.EmployeeAuths.CreatedAt <= toDate);
            }

            if (!string.IsNullOrEmpty(filter.AccountStatus))
            {
                query = query.Where(i => i.EmployeeAuths.AccountStatus.ToUpper() == filter.AccountStatus.ToUpper());
            }

            if (!string.IsNullOrEmpty(filter.EmployeeRole))
            {
                query = query.Where(i => i.EmployeeAuths.EmployeeRole.ToUpper() == filter.EmployeeRole.ToUpper());
            }

            if (!string.IsNullOrEmpty(filter.BranchLocation))
            {
                query = query.Where(i => i.Branch.BranchLocation.ToUpper() == filter.BranchLocation.ToUpper());
            }

            if(!string.IsNullOrEmpty(filter.EmployeeShift))
            {
                query = query.Where(i => i.EmployeeShift.ToUpper() == filter.EmployeeShift.ToUpper());
            }

            var totalEmployees = await query.CountAsync();

            var totalEmployeesPages = (int)Math.Ceiling(
                totalEmployees / (double)filter.PageSize);

            var employees = await query
                .OrderBy(i => i.EmployeeId)
                .Skip((filter.PageCount - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            var data = employees.Select(e => new DisplayAccountProfileDTO
            {
                EmployeeId = e.EmployeeId,
                EmployeeDisplayId = e.EmployeeDisplayId ?? string.Empty,
                BranchId = e.BranchId,
                BranchLocation = e.Branch?.BranchLocation ?? string.Empty,
                ContactNumber = e.ContactNumber,
                Address = e.Address,
                EmployeeShift = string.IsNullOrEmpty(e.EmployeeShift) ? "N/A" : e.EmployeeShift,
                AccountCreated = e.AccountCreated,
                EmployeeImageUrl = e.EmployeeImageUrl,
                FirstName = e.FirstName,
                LastName = e.LastName,
                MiddleName = e.MiddleName,
                Email = e.EmployeeAuths?.Email,
                Status = e.EmployeeAuths?.AccountStatus,
                EmployeeRole = e.EmployeeAuths?.EmployeeRole
            }).ToList();

            return ServiceResult.Ok(new
            {
                totalEmployees,
                totalEmployeesPages,
                filter.PageCount,
                filter.PageSize,
                data
            });
        }

        public async Task<ServiceResult> DisplayAccountById(int id)
        {
            var displayProfile = await dbContext.EmployeeProfiles
                .Include(i => i.EmployeeAuths)
                .Include(i => i.Branch)
                .Where(i => i.EmployeeId == id)
                .Select(i => new DisplayAccountProfileDTO
                {
                    EmployeeId = i.EmployeeId,
                    EmployeeDisplayId = i.EmployeeDisplayId ?? string.Empty,
                    BranchId = i.BranchId,
                    BranchDisplayId = i.Branch != null ? i.Branch.BranchDisplayId : string.Empty,
                    BranchLocation = i.Branch.BranchLocation ?? string.Empty,
                    ContactNumber = i.ContactNumber,
                    Address = i.Address,
                    EmployeeShift = string.IsNullOrEmpty(i.EmployeeShift) ? "N/A" : i.EmployeeShift,
                    AccountCreated = i.AccountCreated,
                    EmployeeImageUrl = i.EmployeeImageUrl,
                    FirstName = i.FirstName ?? "N/A",
                    LastName = i.LastName ?? "N/A",
                    MiddleName = i.MiddleName ?? "N/A",
                    Email = i.EmployeeAuths != null ? i.EmployeeAuths.Email : null,
                    Status = i.EmployeeAuths != null ? i.EmployeeAuths.AccountStatus : null,
                    EmployeeRole = i.EmployeeAuths != null ? i.EmployeeAuths.EmployeeRole : null
                })
                .FirstOrDefaultAsync();

            if (displayProfile == null)
                return ServiceResult.Fail("Profile not found");

            return ServiceResult.Ok(displayProfile);
        }
        public async Task<ServiceResult> AccountFilters()
        {
            var accountStatus = await dbContext.EmployeeAuths
               .Where(p => p.AccountStatus != null)
               .Select(p => p.AccountStatus)
               .Distinct()
               .ToListAsync();
            var employeeRole = await dbContext.EmployeeAuths
                .Where(p => p.EmployeeRole!= null)
                .Select(p => p.EmployeeRole)
                .Distinct()
                .ToListAsync();
            var branchLocation = await dbContext.Branches
                .Select(b => b.BranchLocation)
                .Distinct()
                .ToListAsync();
            var employeeShift = await dbContext.EmployeeProfiles
                .Where(p => p.EmployeeShift != null)
                .Select(p => p.EmployeeShift)
                .Distinct()
                .ToListAsync();
            return ServiceResult.Ok(new
            {
                AccountStatus = accountStatus,
                EmployeeRole = employeeRole,
                branchLocation = branchLocation,
                EmployeeShift = employeeShift
            });
        }
    }
}