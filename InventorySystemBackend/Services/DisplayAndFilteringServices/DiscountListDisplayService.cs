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
                    EF.Functions.Like(d.DiscountName, $"%{filter.Search}%") ||
                    EF.Functions.Like(Convert.ToString(d.DiscountId), $"%{filter.Search}%") ||
                    EF.Functions.Like(d.DiscountPrefix, $"%{filter.Search}%"));
            }

            if (filter.FromDate.HasValue)
            {
                query = query.Where(d => d.DiscountCreated >= filter.FromDate.Value);
            }

            if (filter.ToDate.HasValue)
            {
                query = query.Where(d => d.DiscountCreated <= filter.ToDate.Value);
            }

            if (!string.IsNullOrEmpty(filter.DiscountStatus))
            {
                query = query.Where(d => d.DiscountStatus == filter.DiscountStatus);
            }

            var totalDiscounts = await query.CountAsync();

            var totalDiscountPages = (int)Math.Ceiling(
                totalDiscounts / (double)filter.PageSize);

            var data = await query
                .OrderBy(d => d.DiscountId)
                .Skip((filter.PageCount - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(d => new DisplayDiscountDTO
                {
                    DiscountId = d.DiscountId,
                    DiscountName = d.DiscountName,
                    DiscountPercent = d.DiscountPercent,
                    DiscountAmount = d.DiscountAmount,
                    DiscountStatus = d.DiscountStatus,
                    DiscountPrefix = d.DiscountPrefix
                })
                .ToListAsync();

            return ServiceResult.Ok(new
            {
                totalDiscounts,
                totalDiscountPages,
                filter.PageCount,
                filter.PageSize,
                data
            });
        }

        public async Task<ServiceResult> DisplayDiscountDetails(int id)
        {
            var displayDiscount = await dbContext.Discounts
                .Where(i => i.DiscountId == id)
                .Select(i => new DisplayDiscountDTO
                {
                    DiscountId = i.DiscountId,
                    DiscountName = i.DiscountName,
                    DiscountAmount = i.DiscountAmount,
                    DiscountPercent = i.DiscountPercent,
                    DiscountStatus = i.DiscountStatus,
                    DiscountCreated = i.DiscountCreated,
                    DiscountPrefix = i.DiscountPrefix
                })
                .FirstOrDefaultAsync();

            if (displayDiscount == null)
                return ServiceResult.Fail("Discount not found");

            return ServiceResult.Ok(displayDiscount);
        }

        public async Task<ServiceResult> DiscountFilters()
        {
            var discounts = await dbContext.Discounts
                .Where(d => d.DiscountStatus == "Active")
                .Select(d => new
                {
                    d.DiscountId,
                    d.DiscountName
                })
                .ToListAsync();
            return ServiceResult.Ok(discounts);
        }
    }
}
