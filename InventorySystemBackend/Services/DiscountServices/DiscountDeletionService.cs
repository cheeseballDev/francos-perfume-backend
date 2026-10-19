using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.DiscountDTOs;
using InventorySystemBackend.Models.Entities;

namespace InventorySystemBackend.Services.DiscountServices
{
    public class DiscountDeletionService
    {
        private readonly DatabaseContext dbContext;

        public DiscountDeletionService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> DeleteDiscountAsync(int id, ClaimsGetter claims)
        {
            using var transaction = await dbContext.Database.BeginTransactionAsync();

            try
            {
                var discount = await dbContext.Discounts.FindAsync(id);
                if (discount == null)
                {
                    return ServiceResult.Fail("Discount not found.");
                }

                var user = claims.EmployeeDisplayId;

                dbContext.Discounts.Remove(discount);

                var audit = new AuditLogs
                {
                    EmployeeDisplayId = user,
                    EmployeeName = claims.EmployeeName,
                    BranchLocation = claims.BranchLocation,
                    LogAction = $"Deleted a discount ({discount.DiscountName})",
                    LogModule = "Discount Management",
                    LogTimestamp = DateTime.UtcNow
                };

                dbContext.AuditLogs.Add(audit);

                await dbContext.SaveChangesAsync();
                await transaction.CommitAsync();

                return ServiceResult.Ok("Discount deleted.");
            }
            catch (Exception ex)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail(ex.ToString());
            }

        }
    }
}
