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
                var user = claims.employeeDisplayId;
                var userBranch = claims.branchDisplayId;

                if (dto.DiscountAmount < 0 || dto.DiscountPercent < 0)
                    return ServiceResult.Fail("Discount cannot be set to negative.");

                if (dto.DiscountPercent > 100)
                    return ServiceResult.Fail("Discount percent cannot be greater than 100.");

                var percent = dto.DiscountPercent / 100;

                var discount = new Discounts
                {
                    discount_name = dto.DiscountName,
                    discount_amount = dto.DiscountAmount,
                    discount_percent = percent,
                    discount_status = dto.DiscountStatus,
                    discount_type = dto.DiscountType,
                    discount_created = DateTime.UtcNow,
                    discount_prefix = dto.DiscountPrefix
                };

                dbContext.Discounts.Add(discount);
                await dbContext.SaveChangesAsync();

                var audit = new AuditLogs
                {
                    employee_display_id = user,
                    branch_display_id = userBranch,
                    log_action = $"Added a new discount ({dto.DiscountName})",
                    log_module = "Discount Management",
                    log_timestamp = DateTime.UtcNow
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