using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.DiscountDTOs;
using InventorySystemBackend.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.DiscountServices
{
    public class DiscountCreationService
    {
        private readonly DatabaseContext dbContext;

        public DiscountCreationService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> AddDiscountAsync(AddDiscountDTO dto, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var user = claims.EmployeeDisplayId;
                var userBranch = claims.BranchLocation;

                if (dto.DiscountAmount < 0 || dto.DiscountPercent < 0)
                    return ServiceResult.Fail("Discount cannot be set to negative.");

                if (dto.DiscountPercent > 100)
                    return ServiceResult.Fail("Discount percent cannot be greater than 100.");

                if(dto.DiscountType.ToUpper() != "PERCENTAGE" && dto.DiscountType.ToUpper() != "FIXED")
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

                var discount = new Discounts
                {
                    DiscountName = dto.DiscountName,
                    DiscountAmount = fixedDiscount,
                    DiscountPercent = percentageDiscount / 100,
                    DiscountStatus = dto.DiscountStatus.ToUpper(),
                    DiscountType = dto.DiscountType.ToUpper(),
                    DiscountCreated = DateTime.UtcNow,
                    DiscountPrefix = dto.DiscountPrefix
                };

                dbContext.Discounts.Add(discount);
                await dbContext.SaveChangesAsync();

                var audit = new AuditLogs
                {
                    EmployeeDisplayId = user,
                    BranchLocation = userBranch,
                    LogAction = $"Added a new discount ({dto.DiscountName})",
                    LogModule = "Discount Management",
                    LogTimestamp = DateTime.UtcNow
                };

                dbContext.AuditLogs.Add(audit);
                await dbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                return ServiceResult.Ok("Discount added.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(ex.ToString());
            }
        }
    }
}