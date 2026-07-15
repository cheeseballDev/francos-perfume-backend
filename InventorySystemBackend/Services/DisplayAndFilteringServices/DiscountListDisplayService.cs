using InventorySystemBackend.Data;
using InventorySystemBackend.DTOs.DiscountDTOs;
using InventorySystemBackend.DTOs.FilterDTOs;
using Microsoft.EntityFrameworkCore;

namespace InventorySystemBackend.Services.DisplayAndFilteringServices
{
    public class DiscountListDisplayService
    {
        private readonly DatabaseContext dbContext;

        public DiscountListDisplayService(DatabaseContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<ServiceResult> DisplayDiscounts(DiscountFilterDTO filter)
        {
            var query = dbContext.Discounts.AsQueryable();

            if (!string.IsNullOrEmpty(filter.Search))
            {
                query = query.Where(d =>
                    EF.Functions.Like(d.discount_name, $"%{filter.Search}%") ||
                    EF.Functions.Like(Convert.ToString(d.discount_id), $"%{filter.Search}%") ||
                    EF.Functions.Like(d.discount_prefix, $"%{filter.Search}%"));
            }

            if (filter.FromDate.HasValue)
            {
                query = query.Where(d => d.discount_created >= filter.FromDate.Value);
            }

            if (filter.ToDate.HasValue)
            {
                query = query.Where(d => d.discount_created <= filter.ToDate.Value);
            }

            if (!string.IsNullOrEmpty(filter.Status))
            {
                query = query.Where(d => d.discount_status == filter.Status);
            }

            var totalDiscounts = await query.CountAsync();

            var totalDiscountPages = (int)Math.Ceiling(
                totalDiscounts / (double)filter.PageSize);

            var data = await query
                .OrderBy(d => d.discount_id)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(d => new DisplayDiscountDTO
                {
                    DiscountId = d.discount_id,
                    DiscountName = d.discount_name,
                    DiscountPercent = d.discount_percent,
                    DiscountAmount = d.discount_amount,
                    DiscountStatus = d.discount_status,
                    DiscountPrefix = d.discount_prefix
                })
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                totalDiscounts,
                totalDiscountPages,
                filter.Page,
                filter.PageSize,
                data
            });
        }

        public async Task<ServiceResult> DisplayDiscountDetails(int id)
        {
            var displayDiscount = await dbContext.Discounts
                .Where(i => i.discount_id == id)
                .Select(i => new DisplayDiscountDTO
                {
                    DiscountId = i.discount_id,
                    DiscountName = i.discount_name,
                    DiscountAmount = i.discount_amount,
                    DiscountPercent = i.discount_percent,
                    DiscountStatus = i.discount_status,
                    DiscountCreated = i.discount_created,
                    DiscountPrefix = i.discount_prefix
                })
                .FirstOrDefaultAsync();

            if (displayDiscount == null)
                return ServiceResult.Fail("Discount not found");

            return ServiceResult.Ok(displayDiscount);
        }
    }
}
