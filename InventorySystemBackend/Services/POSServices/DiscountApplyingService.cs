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

            if (discount == null || discount.DiscountStatus == "inactive")
                return total;

            if(discount.DiscountType.ToLower() == "percentage")
            {
                return total * (1 - discount.DiscountPercent);
            }
            else if (discount.DiscountType.ToLower() == "fixed")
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
