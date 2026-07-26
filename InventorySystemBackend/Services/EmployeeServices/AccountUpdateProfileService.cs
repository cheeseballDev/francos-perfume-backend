using System;
using System.Threading.Tasks;
using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.EmployeeDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.EmployeeServices
{
    public class AccountUpdateProfileService
    {
        private readonly DatabaseContext dbContext;

        public AccountUpdateProfileService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> UpdateAccountDetailsAsync(int id, UpdateEmployeeProfileDTO dto, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var employee = await dbContext.EmployeeProfiles.FindAsync(id);

                if (employee == null)
                    return ServiceResult.Fail("Employee not found");

                var branch = await dbContext.Branches
                    .FirstOrDefaultAsync(b => b.BranchId == dto.BranchId);

                if (branch == null)
                    return ServiceResult.Fail("Branch not found");

                // Map standard data
                employee.BranchId = dto.BranchId;
                employee.ContactNumber = dto.ContactNumber;
                employee.Address = dto.Address;
                employee.EmployeeShift = dto.EmployeeShift;
                employee.EmployeeImageUrl = dto.EmployeeImageUrl;

                // Map the newly added physical database columns
                employee.FirstName = dto.FirstName;
                employee.LastName = dto.LastName;
                employee.MiddleName = dto.MiddleName;
                employee.BranchDisplayId = branch.BranchDisplayId ?? string.Empty;

                // Format the legacy full name string safely (guard against nulls)
                var firstTrim = dto.FirstName?.Trim() ?? string.Empty;
                var lastTrim = dto.LastName?.Trim() ?? string.Empty;
                var middleTrim = string.IsNullOrWhiteSpace(dto.MiddleName) ? string.Empty : " " + (dto.MiddleName?.Trim() ?? string.Empty);
                employee.EmployeeFullName = $"{firstTrim}{middleTrim} {lastTrim}".Trim();

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return ServiceResult.Ok(new
                {
                    employee.EmployeeDisplayId,
                    employee.EmployeeFullName,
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