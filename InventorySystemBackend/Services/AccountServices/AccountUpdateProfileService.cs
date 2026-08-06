using DocumentFormat.OpenXml.Spreadsheet;
using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.EmployeeDTOs;
using InventorySystemBackend.Models.Entities;
using InventorySystemBackend.Services;
using Microsoft.EntityFrameworkCore;
using System;
using System.Threading.Tasks;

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
            var role = claims.Role;
            var user = claims.EmployeeDisplayId;
            var userBranch = claims.BranchLocation;
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var employee = await dbContext.EmployeeProfiles.FindAsync(id);
                var employeeAuth = await dbContext.EmployeeAuths.FirstOrDefaultAsync(e => e.EmployeeId == id);

                if (employee == null)
                    return ServiceResult.Fail("Employee not found");

                if(employeeAuth == null)
                    return ServiceResult.Fail("Employee authentication details not found");

                var branch = await dbContext.Branches
                    .FirstOrDefaultAsync(b => b.BranchLocation == dto.BranchLocation);

                if (branch == null)
                    return ServiceResult.Fail("Branch not found");

                employee.BranchId = branch.BranchId;
                employee.ContactNumber = dto.ContactNumber;
                employee.Address = dto.Address;
                employee.EmployeeShift = dto.EmployeeShift;
                employee.EmployeeImageUrl = dto.EmployeeImageUrl;
                employee.FirstName = dto.FirstName;
                employee.LastName = dto.LastName;
                employee.MiddleName = dto.MiddleName;
                employee.BranchDisplayId = branch.BranchDisplayId ?? string.Empty;

                var firstTrim = dto.FirstName?.Trim() ?? string.Empty;
                var lastTrim = dto.LastName?.Trim() ?? string.Empty;
                var middleTrim = string.IsNullOrWhiteSpace(dto.MiddleName) ? string.Empty : " " + (dto.MiddleName?.Trim() ?? string.Empty);

                employeeAuth.Email = dto.Email;
                employeeAuth.EmployeeRole = dto.EmployeeRole;

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                var audit = new AuditLogs
                {
                    EmployeeDisplayId = user,
                    BranchLocation = userBranch,
                    LogAction = $"Updated account ({employee.EmployeeDisplayId})",
                    LogModule = "Employee Management",
                    LogTimestamp = DateTime.UtcNow
                };
                dbContext.AuditLogs.Add(audit);
                await dbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                return ServiceResult.Ok(new
                {
                    employee.EmployeeDisplayId,
                    FullName = $"{employee.FirstName} {employee.MiddleName} {employee.LastName}".Replace("  ", " ").Trim(),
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