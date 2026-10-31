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
                    EF.Functions.ILike(d.DiscountName, $"%{filter.Search}%") ||
                    EF.Functions.ILike(Convert.ToString(d.DiscountId), $"%{filter.Search}%") ||
                    EF.Functions.ILike(d.DiscountPrefix, $"%{filter.Search}%"));
            }

            if (filter.FromDate.HasValue)
            {
                var fromDate = FilipinoTime.StartOfDayUtc(filter.FromDate.Value);

                query = query.Where(i => i.DiscountCreated >= fromDate);
            }

            if (filter.ToDate.HasValue)
            {
                var toDate = FilipinoTime.EndOfDayUtc(filter.ToDate.Value);

                query = query.Where(i => i.DiscountCreated <= toDate);
            }

            if (!string.IsNullOrEmpty(filter.DiscountStatus))
            {
                query = query.Where(d => d.DiscountStatus.ToUpper() == filter.DiscountStatus.ToUpper());
            }
            
            if(!string.IsNullOrEmpty(filter.DiscountType))
            {
                query = query.Where(d => d.DiscountType.ToUpper() == filter.DiscountType.ToUpper());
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
                    DiscountType = d.DiscountType,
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
                    DiscountType = i.DiscountType,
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

            var discountStatus = await dbContext.Discounts
               .Where(p => p.DiscountStatus != null)
               .Select(p => p.DiscountStatus)
               .Distinct()
               .ToListAsync();
            var discountType = await dbContext.Discounts
                .Where(p => p.DiscountType != null)
                .Select(p => p.DiscountType)
                .Distinct()
                .ToListAsync();
            return ServiceResult.Ok(new
            {
                DiscountStatus = discountStatus,
                DiscountType = discountType,
            });
        }
    }
}
