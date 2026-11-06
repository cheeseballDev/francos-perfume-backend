using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.DiscountDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace InventorySystemBackend.Services.DiscountServices
{
    public class DiscountUpdateService
    {
        private readonly DatabaseContext dbContext;
        public DiscountUpdateService(DatabaseContext context)
        {
            dbContext = context;
        }
        public async Task<ServiceResult> UpdateDiscountAsync(int discountId, UpdateDiscountDTO dto, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var user = claims.EmployeeDisplayId;
                var userBranch = claims.BranchLocation;

                var discount = await dbContext.Discounts.FirstOrDefaultAsync(d => d.DiscountId == discountId);
                
                if(discount == null)
                    return ServiceResult.Fail("Discount not found.");

                var nameTaken = await dbContext.Discounts.AnyAsync(d =>
                    d.DiscountId != discountId && d.DiscountName.ToLower() == dto.DiscountName.ToLower());

                if (nameTaken)
                    return ServiceResult.Fail("A discount with this name already exists.");

                var prefixTaken = await dbContext.Discounts.AnyAsync(d =>
                    d.DiscountId != discountId && d.DiscountPrefix == dto.DiscountPrefix);

                if (prefixTaken)
                    return ServiceResult.Fail("A discount with this prefix already exists.");

                if (dto.DiscountAmount < 0 || dto.DiscountPercent < 0)
                    return ServiceResult.Fail("Discount cannot be set to negative.");

                if (dto.DiscountPercent > 100)
                    return ServiceResult.Fail("Discount percent cannot be greater than 100.");

                var discountType = dto.DiscountType;

                if (discountType != "PERCENTAGE" && discountType != "FIXED")
                    return ServiceResult.Fail("Discount type must be either 'Percentage' or 'Fixed'.");

                decimal percentageValue = discountType == "PERCENTAGE" ? Math.Abs(dto.DiscountPercent) : 0;
                decimal fixedValue = discountType == "FIXED" ? Math.Abs(dto.DiscountAmount) : 0;

                if (string.Equals(dto.DiscountType, "FIXED", StringComparison.OrdinalIgnoreCase) && dto.DiscountAmount <= 0)
                    return ServiceResult.Fail("Fixed discounts must be higher than ₱0.");


                discount.DiscountName = dto.DiscountName;
                discount.DiscountAmount = fixedValue;
                discount.DiscountPercent = percentageValue;
                discount.DiscountType = dto.DiscountType.ToUpper();
                discount.DiscountPrefix = dto.DiscountPrefix;

                var audit = new AuditLogs
                {
                    EmployeeDisplayId = user,
                    EmployeeName = claims.EmployeeName,
                    BranchLocation = userBranch,
                    LogAction = $"Updated discount details ({dto.DiscountName})",
                    LogModule = "Discount Management",
                    LogTimestamp = DateTime.UtcNow
                };

                dbContext.AuditLogs.Add(audit);
                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return ServiceResult.Ok("Discount updated.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(ex.InnerException?.Message ?? ex.Message);
            }
        }

        public async Task<ServiceResult> ToggleDiscountStatus(int id, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();
            try
            {
                var role = claims.Role;
                var user = claims.EmployeeDisplayId;
                var userBranch = claims.BranchLocation;

                var discount = await dbContext.Discounts
                    .FirstOrDefaultAsync(x => x.DiscountId == id);

                if (discount == null)
                    return ServiceResult.Fail("Discount record not found");

                var discountStatus = discount.DiscountStatus;

                var logAction = "";
                var message = "";

                if (discountStatus == "ACTIVE")
                {
                    discount.DiscountStatus = "INACTIVE";
                    logAction = $"Deactivated discount ({discount.DiscountName})";
                    message = "Discount deactivated successfully";
                }
                else if (discountStatus == "INACTIVE")
                {
                    discount.DiscountStatus = "ACTIVE";
                    logAction = $"Activated discount ({discount.DiscountName})";
                    message = "Discount reactivated successfully";
                }
                else
                {
                    return ServiceResult.Fail($"Cannot toggle status for discount in state '{discount.DiscountStatus}'.");
                }

                dbContext.AuditLogs.Add(new AuditLogs
                {
                    EmployeeDisplayId = user,
                    EmployeeName = claims.EmployeeName,
                    BranchLocation = userBranch,
                    LogAction = logAction,
                    LogModule = "Discount Management",
                    LogTimestamp = DateTime.UtcNow
                });

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return ServiceResult.Ok(new { message });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(ex.InnerException?.Message ?? ex.Message);
            }
        }
    }
}
