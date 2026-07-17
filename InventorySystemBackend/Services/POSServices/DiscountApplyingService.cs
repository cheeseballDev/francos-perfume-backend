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
                .FirstOrDefaultAsync(d => d.discount_id == discountId);

            if (discount == null || discount.discount_status == "inactive")
                return total;

            if(discount.discount_type.ToLower() == "percentage")
            {
                return total * (1 - discount.discount_percent);
            }
            else if (discount.discount_type.ToLower() == "fixed")
            {
                return Math.Max(0, total - discount.discount_amount);
            }
            else
            {
                return total;
            }
        }
    }
}
