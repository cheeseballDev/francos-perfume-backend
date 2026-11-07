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
                var existingDiscount = await dbContext.Discounts.FirstOrDefaultAsync(d => d.DiscountName.ToLower() == dto.DiscountName.ToLower());

                if (existingDiscount != null)
                    return ServiceResult.Fail("A discount with the same name already exists.");

                var existingDiscountName = await dbContext.Discounts.FirstOrDefaultAsync(d => d.DiscountName == dto.DiscountName);
                if (existingDiscountName != null)
                    return ServiceResult.Fail("A discount with this name already exists.");

                var existingDiscountPrefix = await dbContext.Discounts.FirstOrDefaultAsync(d => d.DiscountPrefix == dto.DiscountPrefix);
                if(existingDiscountPrefix != null)
                    return ServiceResult.Fail("A discount with this prefix already exists.");

                if (dto.DiscountAmount < 0 || dto.DiscountPercent < 0)
                    return ServiceResult.Fail("Discount cannot be set to negative.");

                if (dto.DiscountPercent > 100)
                    return ServiceResult.Fail("Discount percent cannot be greater than 100.");

                var discountType = dto.DiscountType;

                if(discountType != "PERCENTAGE" && discountType != "FIXED")
                    return ServiceResult.Fail("Discount type must be either 'Percentage' or 'Fixed'.");

                decimal percentageValue = discountType == "PERCENTAGE" ? Math.Abs(dto.DiscountPercent) : 0;
                decimal fixedValue = discountType == "FIXED" ? Math.Abs(dto.DiscountAmount) : 0;

                if (string.Equals(dto.DiscountType, "FIXED", StringComparison.OrdinalIgnoreCase) && dto.DiscountAmount <= 0)
                    return ServiceResult.Fail("Fixed discounts must be higher than ₱0.");

                var discount = new Discounts
                {
                    DiscountName = dto.DiscountName,
                    DiscountAmount = fixedValue,
                    DiscountPercent = percentageValue,
                    DiscountStatus = "ACTIVE",
                    DiscountType = dto.DiscountType.ToUpper(),
                    DiscountCreated = DateTime.UtcNow,
                    DiscountPrefix = dto.DiscountPrefix
                };

                dbContext.Discounts.Add(discount);
                await dbContext.SaveChangesAsync();

                var audit = new AuditLogs
                {
                    EmployeeDisplayId = user,
                    EmployeeName = claims.EmployeeName,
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