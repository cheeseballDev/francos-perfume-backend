using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.EmployeeDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace InventorySystemBackend.Services.DisplayAndFilteringServices
{
    public class EmployeeListDisplayService
    {
        private readonly DatabaseContext dbContext;

        public EmployeeListDisplayService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> DisplayEmployees(EmployeeFilterDTO filter, ClaimsGetter claims)
        {
            var query = dbContext.EmployeeProfiles
                .Include(e => e.EmployeeAuths)
                .Include(e => e.Branch)
                .AsQueryable();

            if (claims.role != "owner" && claims.role != "admin")
            {
                query = query.Where(i => i.BranchId == Convert.ToInt32(claims.branchId));
            }

            if (!string.IsNullOrEmpty(filter.Search))
            {
                query = query.Where(i =>
                    EF.Functions.Like(i.EmployeeFullName, $"%{filter.Search}%") ||
                    EF.Functions.Like(i.EmployeeAuths.Email, $"%{filter.Search}%") ||
                    EF.Functions.Like(i.EmployeeDisplayId, $"%{filter.Search}%"));
            }

            if (filter.FromDate.HasValue)
            {
                query = query.Where(i => i.EmployeeAuths.CreatedAt >= filter.FromDate.Value);
            }

            if (filter.ToDate.HasValue)
            {
                query = query.Where(i => i.EmployeeAuths.CreatedAt <= filter.ToDate.Value);
            }

            if (!string.IsNullOrEmpty(filter.Status))
            {
                query = query.Where(i => i.EmployeeAuths.AccountStatus == filter.Status);
            }

            if (!string.IsNullOrEmpty(filter.Role))
            {
                query = query.Where(i => i.EmployeeAuths.EmployeeRole == filter.Role);
            }

            if (filter.Branch.HasValue)
            {
                query = query.Where(i => i.Branch.BranchId == filter.Branch);
            }

            var totalEmployees = await query.CountAsync();

            var totalEmployeesPages = (int)Math.Ceiling(
                totalEmployees / (double)filter.PageSize);

            var employees = await query
                .OrderBy(i => i.EmployeeId)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            var data = employees.Select(e => new DisplayEmployeeProfileDTO
            {
                EmployeeId = e.EmployeeId,
                EmployeeDisplayId = e.EmployeeDisplayId ?? string.Empty,
                BranchId = e.BranchId,
                BranchDisplayId = e.Branch?.BranchDisplayId ?? string.Empty,
                EmployeeFullName = e.EmployeeFullName,
                ContactNumber = e.ContactNumber,
                Address = e.Address,
                EmployeeShift = e.EmployeeShift,
                AccountCreated = e.AccountCreated,
                EmployeeImageUrl = e.EmployeeImageUrl,

                // MAPPED NEW COLUMNS
                FirstName = e.FirstName,
                LastName = e.LastName,
                MiddleName = e.MiddleName,
                Email = e.EmployeeAuths?.Email,
                EmployeeRole = e.EmployeeAuths?.EmployeeRole
            }).ToList();

            return ServiceResult.Ok(new
            {
                totalEmployees,
                totalEmployeesPages,
                filter.Page,
                filter.PageSize,
                data
            });
        }

        public async Task<ServiceResult> DisplayEmployeeById(int id)
        {
            var displayProfile = await dbContext.EmployeeProfiles
                .Include(i => i.EmployeeAuths)
                .Include(i => i.Branch)
                .Where(i => i.EmployeeId == id)
                .Select(i => new DisplayEmployeeProfileDTO
                {
                    EmployeeId = i.EmployeeId,
                    EmployeeDisplayId = i.EmployeeDisplayId ?? string.Empty,
                    BranchId = i.BranchId,
                    BranchDisplayId = i.Branch != null ? i.Branch.BranchDisplayId : string.Empty,
                    EmployeeFullName = i.EmployeeFullName,
                    ContactNumber = i.ContactNumber,
                    Address = i.Address,
                    EmployeeShift = i.EmployeeShift,
                    AccountCreated = i.AccountCreated,
                    EmployeeImageUrl = i.EmployeeImageUrl,

                    // MAPPED NEW COLUMNS
                    FirstName = i.FirstName,
                    LastName = i.LastName,
                    MiddleName = i.MiddleName,
                    Email = i.EmployeeAuths != null ? i.EmployeeAuths.Email : null,
                    EmployeeRole = i.EmployeeAuths != null ? i.EmployeeAuths.EmployeeRole : null
                })
                .FirstOrDefaultAsync();

            if (displayProfile == null)
                return ServiceResult.Fail("Profile not found");

            return ServiceResult.Ok(displayProfile);
        }

        public async Task<ServiceResult> GetProfile(ClaimsGetter claims)
        {
            var employeeId = Convert.ToInt32(claims.employeeId);

            var displayProfile = await dbContext.EmployeeProfiles
                .Include(i => i.EmployeeAuths)
                .Include(i => i.Branch)
                .Where(i => i.EmployeeId == employeeId)
                .Select(i => new DisplayEmployeeProfileDTO
                {
                    EmployeeId = i.EmployeeId,
                    EmployeeDisplayId = i.EmployeeDisplayId ?? string.Empty,
                    BranchId = i.BranchId,
                    BranchDisplayId = i.Branch != null ? i.Branch.BranchDisplayId : string.Empty,
                    EmployeeFullName = i.EmployeeFullName,
                    ContactNumber = i.ContactNumber,
                    Address = i.Address,
                    EmployeeShift = i.EmployeeShift,
                    AccountCreated = i.AccountCreated,
                    EmployeeImageUrl = i.EmployeeImageUrl,

                    // MAPPED NEW COLUMNS
                    FirstName = i.FirstName,
                    LastName = i.LastName,
                    MiddleName = i.MiddleName,
                    Email = i.EmployeeAuths != null ? i.EmployeeAuths.Email : null,
                    EmployeeRole = i.EmployeeAuths != null ? i.EmployeeAuths.EmployeeRole : null
                })
                .FirstOrDefaultAsync();

            if (displayProfile == null)
                return ServiceResult.Fail("Profile not found");

            return ServiceResult.Ok(displayProfile);
        }
    }
}