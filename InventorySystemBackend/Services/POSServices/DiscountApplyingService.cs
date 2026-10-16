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

        public async Task<(decimal, string?)> ApplyDiscount(int? discountId, decimal total)
        {
            if (discountId == 0) return (total, null);

            var discount = await dbContext.Discounts
                .FirstOrDefaultAsync(d => d.DiscountId == discountId);

            if (discount == null)
                return (total, "Discount not found");

            if (discount.DiscountStatus.ToUpper() == "INACTIVE")
                return (total, "Discount is inactive");

            if(discount.DiscountStatus.ToUpper() == "ARCHIVED")
                return (total, "Discount is archived");

            if(discount.DiscountType.ToUpper() == "PERCENTAGE")
            {
                decimal totalDiscount = discount.DiscountPercent / 100;
                return (Math.Max(0, total * (1 - totalDiscount)), null);
            }
            else if (discount.DiscountType.ToUpper() == "FIXED")
            {
                return (Math.Max(0, total - discount.DiscountAmount), null);
            }
            else
            {
                return (total, "Invalid discount type");
            }
        }
    }
}
