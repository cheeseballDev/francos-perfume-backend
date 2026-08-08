using InventorySystemBackend.Data;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services
{
    public class DiscountApplyingService
    {
        private readonly DatabaseContext dbContext;

        public DiscountApplyingService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<decimal> ApplyDiscount(int? discountId, decimal total)
        {
            if (discountId == null) return total;

            var discount = await dbContext.Discounts
                .FirstOrDefaultAsync(d => d.DiscountId == discountId);

            if (discount == null || discount.DiscountStatus.ToUpper() == "INACTIVE" || discount.DiscountStatus.ToUpper() == "ARCHIVED")
                return total;

            if(discount.DiscountType.ToUpper() == "PERCENTAGE")
            {
                return total * (1 - discount.DiscountPercent);
            }
            else if (discount.DiscountType.ToUpper() == "FIXED")
            {
                return Math.Max(0, total - discount.DiscountAmount);
            }
            else
            {
                return total;
            }
        }
    }
}
