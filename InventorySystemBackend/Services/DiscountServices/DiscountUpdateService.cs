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

                if (dto.DiscountAmount < 0 || dto.DiscountPercent < 0)
                    return ServiceResult.Fail("Discount cannot be set to negative.");

                if (dto.DiscountPercent > 100)
                    return ServiceResult.Fail("Discount percent cannot be greater than 100.");

                if (dto.DiscountType.ToUpper() != "PERCENTAGE" && dto.DiscountType.ToUpper() != "FIXED")
                    return ServiceResult.Fail("Discount type must be either 'Percentage' or 'Fixed'.");

                var fixedDiscount = (decimal)0;
                var percentageDiscount = (decimal)0;

                if (dto.DiscountType.ToUpper() == "PERCENTAGE")
                {
                    percentageDiscount = dto.DiscountPercent;
                }
                else if (dto.DiscountType.ToUpper() == "FIXED")
                {
                    fixedDiscount = dto.DiscountAmount;
                }

                discount.DiscountName = dto.DiscountName;
                discount.DiscountAmount = fixedDiscount;
                discount.DiscountPercent = percentageDiscount / 100;
                discount.DiscountStatus = dto.DiscountStatus.ToUpper();
                discount.DiscountType = dto.DiscountType.ToUpper();
                discount.DiscountPrefix = dto.DiscountPrefix;

                var audit = new AuditLogs
                {
                    EmployeeDisplayId = user,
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
                return ServiceResult.Fail(ex.ToString());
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
                    .Include(a => a.DiscountId)
                    .FirstOrDefaultAsync(x => x.DiscountId == id);

                if (discount == null)
                    return ServiceResult.Fail("Discount record not found");

                var logAction = "";
                var message = "";

                if (discount.DiscountStatus.ToUpper() == "ACTIVE")
                {
                    discount.DiscountStatus = "DEACTIVATED";
                    logAction = $"Deactivated discount ({discount.DiscountName})";
                    message = "Discount deactivated successfully";
                }
                else if (discount.DiscountStatus.ToUpper() == "DEACTIVATED")
                {
                    discount.DiscountStatus = "ACTIVE";
                    logAction = $"Activated discount ({discount.DiscountName})";
                    message = "Discount reactivated successfully";
                }
                else
                {
                    return ServiceResult.Fail($"Cannot toggle status for account in state '{discount.DiscountStatus}'.");
                }

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                var audit = new AuditLogs
                {
                    EmployeeDisplayId = user,
                    BranchLocation = userBranch,
                    LogAction = logAction,
                    LogModule = "Discount Management",
                    LogTimestamp = DateTime.UtcNow
                };

                dbContext.AuditLogs.Add(audit);
                await dbContext.SaveChangesAsync();

                return ServiceResult.Ok(new { message });
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(ex.ToString());
            }
        }
    }
}
