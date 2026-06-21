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
            if (!string.IsNullOrEmpty(filter.search))
            {
                query = query.Where(d =>
                    EF.Functions.Like(d.discount_name, $"%{filter.search}%") ||
                    EF.Functions.Like(Convert.ToString(d.discount_id), $"%{filter.search}%") ||
                    EF.Functions.Like(d.discount_prefix, $"%{filter.search}%"));
            }
            if (filter.fromDate.HasValue)
            {
                query = query.Where(d => d.discount_created >= filter.fromDate.Value);
            }
            if (filter.toDate.HasValue)
            {
                query = query.Where(d => d.discount_created <= filter.toDate.Value);
            }
            if (!string.IsNullOrEmpty(filter.status))
            {
                query = query.Where(d => d.discount_status == filter.status);
            }

            var totalDiscounts = await query.CountAsync();

            var totalDiscountPages = (int)Math.Ceiling(
                totalDiscounts / (double)filter.pageSize);

            var data = await query
                .OrderBy(d => d.discount_id)
                .Skip((filter.page - 1) * filter.pageSize)
                .Take(filter.pageSize)
                .Select(d => new DisplayDiscountDTO
                {
                    discount_id = d.discount_id,
                    discount_name = d.discount_name,
                    discount_percent = d.discount_percent,
                    discount_amount = d.discount_amount,
                    discount_status = d.discount_status,
                    discount_prefix = d.discount_prefix
                })
                .ToListAsync();
            return ServiceResult.Ok(new
            {
                totalDiscounts,
                totalDiscountPages,
                filter.page,
                filter.pageSize,
                data
            });
        }
    }
}
