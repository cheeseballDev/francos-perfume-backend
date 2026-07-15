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
                query = query.Where(i => i.branch_id == Convert.ToInt32(claims.branchId));
            }

            if (!string.IsNullOrEmpty(filter.Search))
            {
                query = query.Where(i =>
                    EF.Functions.Like(i.employee_full_name, $"%{filter.Search}%") ||
                    EF.Functions.Like(i.EmployeeAuths.email, $"%{filter.Search}%") ||
                    EF.Functions.Like(i.employee_display_id, $"%{filter.Search}%"));
            }

            if (filter.FromDate.HasValue)
            {
                query = query.Where(i => i.EmployeeAuths.created_at >= filter.FromDate.Value);
            }

            if (filter.ToDate.HasValue)
            {
                query = query.Where(i => i.EmployeeAuths.created_at <= filter.ToDate.Value);
            }

            if (!string.IsNullOrEmpty(filter.Status))
            {
                query = query.Where(i => i.EmployeeAuths.account_status == filter.Status);
            }

            if (!string.IsNullOrEmpty(filter.Role))
            {
                query = query.Where(i => i.EmployeeAuths.employee_role == filter.Role);
            }

            if (filter.Branch.HasValue)
            {
                query = query.Where(i => i.Branch.branch_id == filter.Branch);
            }

            var totalEmployees = await query.CountAsync();

            var totalEmployeesPages = (int)Math.Ceiling(
                totalEmployees / (double)filter.PageSize);

            var employees = await query
                .OrderBy(i => i.employee_id)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync();

            var data = employees.Select(e => new DisplayEmployeeProfileDTO
            {
                EmployeeId = e.employee_id,
                EmployeeDisplayId = e.employee_display_id,
                BranchId = e.branch_id,
                BranchDisplayId = e.Branch?.branch_display_id,
                EmployeeFullName = e.employee_full_name,
                ContactNumber = e.contact_number,
                Address = e.address,
                EmployeeShift = e.employee_shift,
                AccountCreated = e.account_created,
                EmployeeImageUrl = e.employee_image_url,

                // MAPPED NEW COLUMNS
                FirstName = e.first_name,
                LastName = e.last_name,
                MiddleName = e.middle_name,
                Email = e.EmployeeAuths?.email,
                EmployeeRole = e.EmployeeAuths?.employee_role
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
                .Where(i => i.employee_id == id)
                .Select(i => new DisplayEmployeeProfileDTO
                {
                    EmployeeId = i.employee_id,
                    EmployeeDisplayId = i.employee_display_id,
                    BranchId = i.branch_id,
                    BranchDisplayId = i.Branch.branch_display_id,
                    EmployeeFullName = i.employee_full_name,
                    ContactNumber = i.contact_number,
                    Address = i.address,
                    EmployeeShift = i.employee_shift,
                    AccountCreated = i.account_created,
                    EmployeeImageUrl = i.employee_image_url,

                    // MAPPED NEW COLUMNS
                    FirstName = i.first_name,
                    LastName = i.last_name,
                    MiddleName = i.middle_name,
                    Email = i.EmployeeAuths != null ? i.EmployeeAuths.email : null,
                    EmployeeRole = i.EmployeeAuths != null ? i.EmployeeAuths.employee_role : null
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
                .Where(i => i.employee_id == employeeId)
                .Select(i => new DisplayEmployeeProfileDTO
                {
                    EmployeeId = i.employee_id,
                    EmployeeDisplayId = i.employee_display_id,
                    BranchId = i.branch_id,
                    BranchDisplayId = i.Branch.branch_display_id,
                    EmployeeFullName = i.employee_full_name,
                    ContactNumber = i.contact_number,
                    Address = i.address,
                    EmployeeShift = i.employee_shift,
                    AccountCreated = i.account_created,
                    EmployeeImageUrl = i.employee_image_url,

                    // MAPPED NEW COLUMNS
                    FirstName = i.first_name,
                    LastName = i.last_name,
                    MiddleName = i.middle_name,
                    Email = i.EmployeeAuths != null ? i.EmployeeAuths.email : null,
                    EmployeeRole = i.EmployeeAuths != null ? i.EmployeeAuths.employee_role : null
                })
                .FirstOrDefaultAsync();

            if (displayProfile == null)
                return ServiceResult.Fail("Profile not found");

            return ServiceResult.Ok(displayProfile);
        }
    }
}