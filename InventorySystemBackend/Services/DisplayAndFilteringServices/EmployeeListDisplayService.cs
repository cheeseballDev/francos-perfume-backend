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

            if (!string.IsNullOrEmpty(filter.search))
            {
                query = query.Where(i =>
                    EF.Functions.Like(i.employee_full_name, $"%{filter.search}%") ||
                    EF.Functions.Like(i.EmployeeAuths.email, $"%{filter.search}%") ||
                    EF.Functions.Like(i.employee_display_id, $"%{filter.search}%"));
            }
            if (filter.fromDate.HasValue)
            {
                query = query.Where(i => i.EmployeeAuths.created_at >= filter.fromDate.Value);
            }
            if (filter.toDate.HasValue)
            {
                query = query.Where(i => i.EmployeeAuths.created_at <= filter.toDate.Value);
            }
            if (!string.IsNullOrEmpty(filter.status))
            {
                query = query.Where(i => i.EmployeeAuths.account_status == filter.status);
            }
            if (!string.IsNullOrEmpty(filter.role))
            {
                query = query.Where(i => i.EmployeeAuths.employee_role == filter.role);
            }
            if (filter.branch.HasValue)
            {
                query = query.Where(i => i.Branch.branch_id == filter.branch);
            }

            var totalEmployees = await query.CountAsync();
            var totalEmployeesPages = (int)Math.Ceiling(totalEmployees / (double)filter.pageSize);
            var employees = await query
                .OrderBy(i => i.employee_id)
                .Skip((filter.page - 1) * filter.pageSize)
                .Take(filter.pageSize)
                .ToListAsync();

            var data = employees.Select(e => new DisplayEmployeeProfileDTO
            {
                employee_id = e.employee_id,
                employee_display_id = e.employee_display_id,
                branch_id = e.branch_id,
                branch_display_id = e.Branch?.branch_display_id,
                employee_full_name = e.employee_full_name,
                contact_number = e.contact_number,
                address = e.address,
                employee_shift = e.employee_shift,
                account_created = e.account_created,
                employee_image_url = e.employee_image_url,

                // MAPPED NEW COLUMNS
                first_name = e.first_name,
                last_name = e.last_name,
                middle_name = e.middle_name,
                email = e.EmployeeAuths?.email,
                employee_role = e.EmployeeAuths?.employee_role
            }).ToList();

            return ServiceResult.Ok(new
            {
                totalEmployees,
                totalEmployeesPages,
                filter.page,
                filter.pageSize,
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
                    employee_id = i.employee_id,
                    employee_display_id = i.employee_display_id,
                    branch_id = i.branch_id,
                    branch_display_id = i.Branch.branch_display_id,
                    employee_full_name = i.employee_full_name,
                    contact_number = i.contact_number,
                    address = i.address,
                    employee_shift = i.employee_shift,
                    account_created = i.account_created,
                    employee_image_url = i.employee_image_url,

                    // MAPPED NEW COLUMNS
                    first_name = i.first_name,
                    last_name = i.last_name,
                    middle_name = i.middle_name,
                    email = i.EmployeeAuths != null ? i.EmployeeAuths.email : null,
                    employee_role = i.EmployeeAuths != null ? i.EmployeeAuths.employee_role : null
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
                    employee_id = i.employee_id,
                    employee_display_id = i.employee_display_id,
                    branch_id = i.branch_id,
                    branch_display_id = i.Branch.branch_display_id,
                    employee_full_name = i.employee_full_name,
                    contact_number = i.contact_number,
                    address = i.address,
                    employee_shift = i.employee_shift,
                    account_created = i.account_created,
                    employee_image_url = i.employee_image_url,

                    // MAPPED NEW COLUMNS
                    first_name = i.first_name,
                    last_name = i.last_name,
                    middle_name = i.middle_name,
                    email = i.EmployeeAuths != null ? i.EmployeeAuths.email : null,
                    employee_role = i.EmployeeAuths != null ? i.EmployeeAuths.employee_role : null
                })
                .FirstOrDefaultAsync();

            if (displayProfile == null)
                return ServiceResult.Fail("Profile not found");

            return ServiceResult.Ok(displayProfile);
        }
    }
}