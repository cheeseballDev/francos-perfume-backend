using System;
using System.Threading.Tasks;
using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.EmployeeDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.EmployeeServices
{
    public class EmployeeUpdateProfileService
    {
        private readonly DatabaseContext dbContext;

        public EmployeeUpdateProfileService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> UpdateProfileAsync(int id, UpdateEmployeeProfileDTO dto, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var employee = await dbContext.EmployeeProfiles.FindAsync(id);

                if (employee == null)
                    return ServiceResult.Fail("Employee not found");

                var branch = await dbContext.Branches
                    .FirstOrDefaultAsync(b => b.branch_id == dto.BranchId);

                if (branch == null)
                    return ServiceResult.Fail("Branch not found");

                // Map standard data
                employee.branch_id = dto.BranchId;
                employee.contact_number = dto.ContactNumber;
                employee.address = dto.Address;
                employee.employee_shift = dto.EmployeeShift;
                employee.employee_image_url = dto.EmployeeImageUrl;

                // Map the newly added physical database columns
                employee.first_name = dto.FirstName;
                employee.last_name = dto.LastName;
                employee.middle_name = dto.MiddleName;
                employee.branch_display_id = branch.branch_display_id;

                // Format the legacy full name string
                var middle = string.IsNullOrWhiteSpace(dto.MiddleName) ? "" : $" {dto.MiddleName.Trim()}";
                employee.employee_full_name = $"{dto.FirstName.Trim()}{middle} {dto.LastName.Trim()}";

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return ServiceResult.Ok(new
                {
                    employee.employee_display_id,
                    employee.employee_full_name,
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